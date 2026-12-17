/**
 * Export levels and golden traces for the Unity port.
 *   npm run export:unity
 * Writes into unity/SnackJam/Assets/_Project/:
 *   Resources/Levels/level-NN.json   levels in a JsonUtility-friendly shape (sand columns wrapped as {cells})
 *   Tests/EditMode/Golden/traces.json what the TypeScript rules did, step by step, for the C# port to match
 */
import { mkdirSync, writeFileSync } from "node:fs";
import { dirname, resolve } from "node:path";
import { fileURLToPath } from "node:url";
import { replayCrowd, serve, startCrowd, type CrowdState } from "../src/game/crowd";
import { GameController } from "../src/game/gameController";
import { hintLine, solve } from "../src/game/solver";
import { LEVELS } from "../src/levels";
import type { IngredientColor, LevelDef } from "../src/game/types";

const root = resolve(dirname(fileURLToPath(import.meta.url)), "../../../unity/SnackJam/Assets/_Project");
const pad = (n: number) => String(n).padStart(2, "0");

function unityLevel(l: LevelDef) {
  return {
    id: l.id,
    band: l.band ?? "",
    bays: l.bays,
    gridWidth: l.gridWidth,
    gridHeight: l.gridHeight,
    trucks: l.trucks.map((t) => ({ ...t, length: t.length ?? 1, frozen: t.frozen ?? 0, hidden: t.hidden ?? false })),
    blockers: l.blockers,
    sand: l.sand.columns.map((cells) => ({ cells })),
    tutorial: l.tutorial ?? "",
    world: l.world ?? "night",
    tide: l.tide ?? { rows: 0, period: 0 },
    gates: l.gates ?? [],
    window: l.window ?? 0,
  };
}

/** Replays actions like GameScene does: crowd serves departures, undo rewinds them. */
function record(level: LevelDef, actions: string[]) {
  const c = GameController.fromLevel(level);
  const start = startCrowd(level.trucks.map((t) => t.color), level.id);
  let crowd: CrowdState = start;
  const departures: IngredientColor[][] = [];
  return actions.map((action) => {
    let ok: boolean;
    let reason = "";
    let events: { type: string; truckId: string; bay: number; pile: number; count: number }[] = [];
    if (action === "undo") {
      ok = c.undo();
      if (ok) {
        departures.pop();
        crowd = replayCrowd(start, departures.flat());
      }
    } else if (action === "+bay") {
      ok = c.useExtraBay();
      if (ok) departures.push([]);
    } else {
      const color = (id: string) => c.getSnapshot().trucks.find((t) => t.id === id)!.color;
      const res = c.tapTruck(action);
      ok = res.ok;
      reason = res.reason ?? "";
      events = res.events;
      if (ok) {
        const gone = res.events.filter((e) => e.type === "depart").map((e) => color(e.truckId));
        departures.push(gone);
        for (const g of gone) crowd = serve(crowd, g).state;
      }
    }
    return {
      action,
      ok,
      reason,
      events,
      stateKey: c.stateKey(),
      phase: c.currentPhase,
      queue: crowd.queue.join(","),
      vip: crowd.vip.map((v) => (v ? 1 : 0)).join(","),
      mood: crowd.mood,
      tips: crowd.tips,
      hidden: c.getSnapshot().trucks.filter((t) => t.hidden).map((t) => t.id).join(","),
    };
  });
}

/** Seeded random play: legal and illegal taps, extra bay and undo, so every branch shows up. */
function randomActions(level: LevelDef, seed: number): string[] {
  let s = seed >>> 0;
  const rand = () => ((s = (Math.imul(s, 1664525) + 1013904223) >>> 0) / 4294967296);
  const c = GameController.fromLevel(level);
  const out: string[] = [];
  for (let i = 0; i < 80 && c.currentPhase === "playing"; i++) {
    const r = rand();
    const ids = level.trucks.map((_, k) => `truck-${k}`);
    const action = r < 0.08 ? "undo" : r < 0.14 ? "+bay" : ids[Math.floor(rand() * ids.length)];
    out.push(action);
    if (action === "undo") c.undo();
    else if (action === "+bay") c.useExtraBay();
    else c.tapTruck(action);
  }
  return out;
}

mkdirSync(`${root}/Resources/Levels`, { recursive: true });
mkdirSync(`${root}/Tests/EditMode/Golden`, { recursive: true });
const traces = LEVELS.map((level) => {
  writeFileSync(`${root}/Resources/Levels/level-${pad(level.id)}.json`, JSON.stringify(unityLevel(level), null, 2) + "\n");
  const c = GameController.fromLevel(level);
  const crowd = startCrowd(level.trucks.map((t) => t.color), level.id);
  const solveLine = solve(c, 60_000) ?? [];
  return {
    levelId: level.id,
    solve: solveLine,
    hint: hintLine(c, crowd) ?? [],
    solveSteps: record(level, solveLine),
    randomSteps: record(level, randomActions(level, level.id * 7919)),
  };
});
writeFileSync(`${root}/Tests/EditMode/Golden/traces.json`, JSON.stringify({ levels: traces }) + "\n");
console.log(`exported ${LEVELS.length} levels and traces to ${root}`);
