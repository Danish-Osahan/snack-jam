/**
 * Level pipeline (docs/MASTER_PLAN.md §5).
 *
 *   npm run levels            regenerate src/levels/level-NN.json from SPECS below
 *   npm run levels -- report  only print measured difficulty of the levels on disk
 *
 * Generation is seeded, so the same SPECS always produce the same levels.
 * A level is kept only if random play wins at least once (which proves it is solvable
 * without boosters) and its random-play win rate falls inside the requested band.
 */
import { mkdirSync, readdirSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { randomWinRate, rng } from "../src/game/difficulty";
import { loadLevel } from "../src/game/levelLoader";
import { DELTA, truckCells } from "../src/game/parkingGrid";
import type { Facing, IngredientColor, TruckDef } from "../src/game/types";

const OUT = join(dirname(fileURLToPath(import.meta.url)), "../src/levels");
const COLORS: IngredientColor[] = ["red", "blue", "green", "yellow", "purple"];
const MAX_PILE = 10;
const WINDOW = 3;
const BANDS = { tutorial: [0.8, 1], easy: [0.4, 0.8], medium: [0.15, 0.4], hard: [0.03, 0.15] } as const;
type Band = keyof typeof BANDS;

interface Spec {
  band: Band;
  grid: [number, number];
  trucks: number;
  colors: number;
  bays: number;
  piles: number;
  facings?: Facing[];
  /** Chance that a truck is 3 cells long (the rest are 2). */
  long?: number;
  blockers?: number;
  tutorial?: string;
  /** Beach: the bottom row floods; the tide turns every `tide` trucks leaving the lot. */
  tide?: number;
  /** Snow: how many trucks start snowed in. */
  frozen?: number;
  /** Park: barrier gates on empty road cells; each opens after 1-3 trucks leave. */
  gates?: number;
  /** Park: mystery trucks (dish hidden until their road is clear). */
  hidden?: number;
}

/** Chapters: 1-10 Night Market, 11-20 Beach (tide), 21-30 Snow (snowed-in trucks), 31-60 Park (gates, mystery trucks). */
const worldOf = (id: number) => (id <= 10 ? "night" : id <= 20 ? "beach" : id <= 30 ? "snow" : "park");

type RawLevel = Record<string, unknown>;

const N: Facing[] = ["N"];
const ALL: Facing[] = ["N", "E", "S", "W"];

/** Hand-written levels that introduce a mechanic. Keyed by level id. Trucks are 2 cells long: (x, y) is the front. */
const HAND: Record<number, RawLevel> = {
  1: {
    band: "tutorial",
    bays: 2,
    gridWidth: 4,
    gridHeight: 4,
    trucks: [{ x: 1, y: 1, facing: "N", color: "red", capacity: 2, length: 2 }],
    blockers: [],
    sand: { width: 1, columns: [["red", "red"]] },
    tutorial: "Tap the truck. It parks on a tray and fills up with its color.",
  },
  2: {
    band: "tutorial",
    bays: 2,
    gridWidth: 4,
    gridHeight: 4,
    trucks: [
      { x: 0, y: 1, facing: "N", color: "blue", capacity: 2, length: 2 },
      { x: 3, y: 1, facing: "N", color: "red", capacity: 3, length: 2 },
    ],
    blockers: [],
    sand: { width: 2, columns: [["blue", "blue", "red"], ["red", "red"]] },
    tutorial: "A parked truck takes its color from the bottom of any pile.",
  },
  4: {
    band: "tutorial",
    bays: 1,
    gridWidth: 4,
    gridHeight: 4,
    trucks: [
      { x: 0, y: 1, facing: "N", color: "red", capacity: 2, length: 2 },
      { x: 3, y: 1, facing: "N", color: "green", capacity: 1, length: 2 },
    ],
    blockers: [],
    sand: { width: 1, columns: [["green", "red", "red"]] },
    tutorial: "Only the bottom of a pile can be taken. Red is buried, so send green first.",
  },
  8: {
    band: "tutorial",
    bays: 2,
    gridWidth: 4,
    gridHeight: 4,
    trucks: [
      { x: 1, y: 1, facing: "E", color: "red", capacity: 2, length: 2 },
      { x: 2, y: 1, facing: "N", color: "blue", capacity: 2, length: 2 },
      { x: 2, y: 3, facing: "W", color: "green", capacity: 2, length: 2 },
    ],
    blockers: [],
    sand: { width: 2, columns: [["blue", "blue", "green"], ["red", "red", "green"]] },
    tutorial: "Trucks drive the way they point. Clear the road ahead of them first.",
  },
};

// Every truck is at least 2 cells long, so its shape shows which way it drives; `long` is the chance of 3.
// Lots are packed (about 75-85% of cells taken), so a hard level is a real jam.
const SPECS: Record<number, Spec> = {
  3: { band: "tutorial", grid: [4, 5], trucks: 4, colors: 3, bays: 3, piles: 2, tutorial: "Serve the NEXT customer first: bigger tips, and your chain grows." },
  5: {
    band: "easy",
    grid: [4, 6],
    trucks: 6,
    colors: 3,
    bays: 3,
    piles: 3,
    tutorial: "Only the 3 customers at the counter can be served. A full truck waits on its tray until its customer is there.",
  },
  6: {
    band: "easy",
    grid: [4, 6],
    trucks: 6,
    colors: 3,
    bays: 2,
    piles: 3,
    tutorial: "Stuck with full trays? +Tray opens one more, once per level.",
  },
  7: { band: "medium", grid: [4, 6], trucks: 8, colors: 3, bays: 3, piles: 3 },
  9: { band: "easy", grid: [5, 7], trucks: 10, colors: 3, bays: 3, piles: 3, facings: ALL },
  10: { band: "hard", grid: [5, 7], trucks: 11, colors: 4, bays: 3, piles: 4, facings: ALL },
  11: {
    band: "easy",
    grid: [5, 7],
    trucks: 9,
    colors: 3,
    bays: 3,
    piles: 3,
    facings: ALL,
    tide: 3,
    tutorial: "Every 3 trucks that leave, the tide comes in. Nothing drives through the water.",
  },
  12: { band: "medium", grid: [5, 7], trucks: 12, colors: 4, bays: 3, piles: 4, facings: ALL, tide: 3 },
  13: { band: "medium", grid: [5, 7], trucks: 12, colors: 4, bays: 3, piles: 4, facings: ALL, blockers: 2 },
  14: { band: "medium", grid: [5, 8], trucks: 14, colors: 4, bays: 3, piles: 4, facings: ALL, tide: 3 },
  15: {
    band: "tutorial",
    grid: [5, 7],
    trucks: 6,
    colors: 3,
    bays: 3,
    piles: 3,
    facings: ALL,
    long: 0.6,
    tutorial: "Extra-long trucks carry more, and block more.",
  },
  16: { band: "medium", grid: [5, 8], trucks: 14, colors: 4, bays: 3, piles: 4, facings: ALL, long: 0.25, tide: 4 },
  17: { band: "medium", grid: [5, 8], trucks: 15, colors: 4, bays: 3, piles: 4, facings: ALL, long: 0.2 },
  18: { band: "easy", grid: [5, 8], trucks: 14, colors: 4, bays: 4, piles: 4, facings: ALL, long: 0.2, tide: 3 },
  19: { band: "medium", grid: [6, 8], trucks: 16, colors: 5, bays: 3, piles: 5, facings: ALL, long: 0.2, blockers: 2 },
  20: { band: "hard", grid: [6, 8], trucks: 17, colors: 5, bays: 3, piles: 5, facings: ALL, long: 0.2, tide: 3 },
  21: {
    band: "easy",
    grid: [6, 8],
    trucks: 16,
    colors: 4,
    bays: 4,
    piles: 4,
    facings: ALL,
    long: 0.2,
    frozen: 2,
    tutorial: "Snowed in! The number is how many trucks must leave before it can dig out.",
  },
  22: { band: "medium", grid: [6, 9], trucks: 18, colors: 5, bays: 4, piles: 5, facings: ALL, long: 0.25 , frozen: 3 },
  23: { band: "medium", grid: [6, 9], trucks: 19, colors: 5, bays: 4, piles: 5, facings: ALL, long: 0.25, blockers: 2 },
  24: { band: "medium", grid: [6, 9], trucks: 19, colors: 5, bays: 4, piles: 5, facings: ALL, long: 0.25 , frozen: 3 },
  25: { band: "hard", grid: [6, 9], trucks: 20, colors: 5, bays: 4, piles: 5, facings: ALL, long: 0.25 , frozen: 4 },
  26: { band: "easy", grid: [7, 9], trucks: 20, colors: 5, bays: 4, piles: 5, facings: ALL, long: 0.3 , frozen: 3 },
  27: { band: "medium", grid: [7, 9], trucks: 21, colors: 5, bays: 4, piles: 5, facings: ALL, long: 0.3, blockers: 2 },
  28: { band: "medium", grid: [7, 9], trucks: 22, colors: 5, bays: 4, piles: 5, facings: ALL, long: 0.3 , frozen: 4 },
  29: { band: "medium", grid: [7, 9], trucks: 22, colors: 5, bays: 4, piles: 5, facings: ALL, long: 0.3 , frozen: 4 },
  30: { band: "hard", grid: [7, 9], trucks: 23, colors: 5, bays: 4, piles: 5, facings: ALL, long: 0.3 , frozen: 5 },
  ...park(),
};

/** Park, 31-60: gates first (31-35), mystery trucks from 36, both together from 41. Bands cycle easy/medium/medium/hard. */
function park(): Record<number, Spec> {
  const specs: Record<number, Spec> = {};
  const bands: Band[] = ["easy", "medium", "medium", "hard"];
  for (let id = 31; id <= 60; id++) {
    const step = id - 31; // 0..29
    const big = step >= 15;
    specs[id] = {
      band: id === 31 || id === 36 ? "easy" : bands[step % 4],
      grid: big ? [7, 9] : [6, 9],
      trucks: (big ? 19 : 16) + (step % 4) + (bands[step % 4] === "easy" ? -2 : 0),
      colors: 5,
      bays: 4,
      piles: 5,
      facings: ALL,
      long: 0.25,
      gates: id < 36 ? 1 + (step % 2) : id < 41 ? 0 : 1 + (step % 3 === 0 ? 1 : 0),
      hidden: id < 36 ? 0 : 2 + Math.floor(step / 8),
    };
  }
  specs[60].band = "hard"; // chapter finale
  specs[31].tutorial = "Barrier! It lifts once the number of trucks shown have left the lot.";
  specs[36].tutorial = "Mystery trucks hide their dish until their road out is clear.";
  return specs;
}

function build(spec: Spec, seed: number): RawLevel | null {
  const random = rng(seed);
  const int = (lo: number, hi: number) => lo + Math.floor(random() * (hi - lo + 1));
  const pick = <T>(xs: T[]) => xs[Math.floor(random() * xs.length)];
  const [gw, gh] = spec.grid;
  const key = (x: number, y: number) => `${x},${y}`;
  const inside = (x: number, y: number) => x >= 0 && y >= 0 && x < gw && y < gh;

  const blockers: { x: number; y: number }[] = [];
  const taken = new Set<string>();
  while (blockers.length < (spec.blockers ?? 0)) {
    const b = { x: int(0, gw - 1), y: int(0, gh - 1) };
    if (taken.has(key(b.x, b.y))) continue;
    taken.add(key(b.x, b.y));
    blockers.push(b);
  }

  /** Cells from the truck's front to the grid edge. */
  const exitPath = (t: TruckDef) => {
    const { dx, dy } = DELTA[t.facing];
    const cells: string[] = [];
    for (let x = t.x + dx, y = t.y + dy; inside(x, y); x += dx, y += dy) cells.push(key(x, y));
    return cells;
  };

  // Trucks are placed in REVERSE leaving order: each new truck has a clear way out past
  // everything already placed, so the lot can always be emptied (newest first).
  // Among candidates we prefer the one that blocks the most earlier trucks: that is the jam.
  const trucks: TruckDef[] = [];
  for (let i = 0; i < spec.trucks; i++) {
    let best: { truck: TruckDef; score: number } | null = null;
    for (let attempt = 0; attempt < 160; attempt++) {
      const truck: TruckDef = {
        x: int(0, gw - 1),
        y: int(0, gh - 1),
        facing: pick(spec.facings ?? N),
        color: "red",
        capacity: 1,
        length: random() < (spec.long ?? 0) ? 3 : 2,
      };
      const cells = truckCells({ ...truck, length: truck.length ?? 1 });
      if (!cells.every((c) => inside(c.x, c.y) && !taken.has(key(c.x, c.y)))) continue;
      if (exitPath(truck).some((c) => taken.has(c))) continue;
      const mine = new Set(cells.map((c) => key(c.x, c.y)));
      const blocks = trucks.filter((t) => exitPath(t).some((c) => mine.has(c))).length;
      const score = blocks + random() * 0.6;
      if (!best || score > best.score) best = { truck, score };
    }
    if (!best) return null;
    trucks.push(best.truck);
    for (const c of truckCells({ ...best.truck, length: best.truck.length ?? 1 })) taken.add(key(c.x, c.y));
  }

  // Snow in the trucks that block the most others: then the snow decides the order you can clear the lot in.
  // That can make a level unsolvable; generate() only keeps levels random play can still win.
  const cellsOf = (t: TruckDef) => new Set(truckCells({ ...t, length: t.length ?? 1 }).map((c) => key(c.x, c.y)));
  const blocking = trucks.map((t) => {
    const mine = cellsOf(t);
    return trucks.filter((o) => o !== t && exitPath(o).some((c) => mine.has(c))).length + random() * 0.5;
  });
  const order = trucks.map((_, i) => i).sort((a, b) => blocking[b] - blocking[a]);
  for (const i of order.slice(0, spec.frozen ?? 0)) trucks[i].frozen = int(2, Math.min(5, trucks.length - 2));

  // Gates go on empty cells that sit on the most trucks' roads out.
  const gates: { x: number; y: number; opens: number }[] = [];
  for (let g = 0; g < (spec.gates ?? 0); g++) {
    let best: { x: number; y: number; n: number } | null = null;
    for (let x = 0; x < gw; x++)
      for (let y = 0; y < gh; y++) {
        if (taken.has(key(x, y))) continue;
        const n = trucks.filter((t) => exitPath(t).includes(key(x, y))).length + random() * 0.5;
        if (n >= 1 && (!best || n > best.n)) best = { x, y, n };
      }
    if (!best) return null;
    taken.add(key(best.x, best.y));
    gates.push({ x: best.x, y: best.y, opens: int(1, 3) });
  }
  // Mystery trucks: only ones that start boxed in, so the reveal means something.
  const boxed = trucks.filter((t) => exitPath(t).some((c) => taken.has(c)));
  for (let k = 0; k < (spec.hidden ?? 0) && boxed.length; k++) boxed.splice(int(0, boxed.length - 1), 1)[0].hidden = true;

  const palette = COLORS.slice(0, spec.colors);
  const runs: { color: IngredientColor; n: number }[] = [];
  trucks.forEach((t, i) => {
    t.color = palette[i % palette.length];
    t.capacity = t.length === 3 ? int(2, 3) : int(1, 2);
    const first = random() < 0.5 ? t.capacity : int(1, t.capacity - 1);
    runs.push({ color: t.color, n: first });
    if (first < t.capacity) runs.push({ color: t.color, n: t.capacity - first });
  });
  for (let i = runs.length - 1; i > 0; i--) {
    const j = int(0, i);
    [runs[i], runs[j]] = [runs[j], runs[i]];
  }
  // Shuffle trucks too so array order does not leak the leaving order.
  for (let i = trucks.length - 1; i > 0; i--) {
    const j = int(0, i);
    [trucks[i], trucks[j]] = [trucks[j], trucks[i]];
  }

  const columns: IngredientColor[][] = Array.from({ length: spec.piles }, () => []);
  for (const run of runs) {
    const fits = columns.filter((c) => c.length + run.n <= MAX_PILE);
    if (fits.length === 0) return null;
    const column = pick(fits);
    for (let k = 0; k < run.n; k++) column.push(run.color);
  }

  return {
    band: spec.band,
    bays: spec.bays,
    gridWidth: gw,
    gridHeight: gh,
    trucks,
    blockers,
    sand: { width: spec.piles, columns },
    tutorial: spec.tutorial ?? null,
    // Serving window from level 5 on: only the first 3 customers can be served.
    window: WINDOW,
    ...(spec.tide ? { tide: { rows: 1, period: spec.tide } } : {}),
    ...(gates.length ? { gates } : {}),
  };
}

function generate(id: number, spec: Spec): { raw: RawLevel; winRate: number; seed: number; inBand: boolean } {
  const [lo, hi] = BANDS[spec.band];
  const mid = (lo + hi) / 2;
  let fallback: { raw: RawLevel; winRate: number; seed: number } | null = null;
  for (let attempt = 0; attempt < 600; attempt++) {
    const seed = id * 10_000 + attempt;
    const raw = build(spec, seed);
    if (!raw) continue;
    if (id < 5) delete raw.window; // the serving window is taught on level 5
    const winRate = randomWinRate(loadLevel({ id, ...raw }), 300, seed);
    if (winRate === 0) continue; // not proven solvable
    if (winRate >= lo && winRate <= hi) return { raw, winRate, seed, inBand: true };
    if (!fallback || Math.abs(winRate - mid) < Math.abs(fallback.winRate - mid)) fallback = { raw, winRate, seed };
  }
  if (!fallback) throw new Error(`level ${id}: no solvable candidate; loosen its spec`);
  return { ...fallback, inBand: false };
}

function pretty(raw: RawLevel): string {
  // One truck / pile per line keeps diffs readable.
  return JSON.stringify(raw, (_, v) => v, 2)
    .replace(/\{\n\s+"x": (\d+),\n\s+"y": (\d+)([^}]*?)\n\s+\}/g, (_, x, y, rest: string) => {
      return `{ "x": ${x}, "y": ${y}${rest.replace(/\n\s+/g, " ")} }`;
    })
    .replace(/\[\n\s+("(?:red|blue|green|yellow|purple)"[^\]]*?)\n\s+\]/g, (_, body: string) => {
      return `[${body.replace(/\n\s+/g, " ")}]`;
    });
}

function report() {
  console.log("level  band      winRate  trucks  bays  piles");
  for (const file of readdirSync(OUT).filter((f) => /^level-\d+\.json$/.test(f)).sort()) {
    const raw = JSON.parse(readFileSync(join(OUT, file), "utf8"));
    const level = loadLevel(raw);
    const rate = randomWinRate(level, 1000, 7);
    console.log(
      `${String(level.id).padStart(5)}  ${(level.band ?? "-").padEnd(8)}  ${rate.toFixed(3).padStart(7)}  ` +
        `${String(level.trucks.length).padStart(6)}  ${String(level.bays).padStart(4)}  ${String(level.sand.width).padStart(5)}`,
    );
  }
}

if (process.argv.includes("report")) {
  report();
} else {
  mkdirSync(OUT, { recursive: true });
  for (const f of readdirSync(OUT)) if (/^level-\d+\.json$/.test(f)) rmSync(join(OUT, f));
  const ids = [...Object.keys(HAND), ...Object.keys(SPECS)].map(Number).sort((a, b) => a - b);
  for (const id of ids) {
    let raw: RawLevel;
    let meta: Record<string, unknown>;
    if (HAND[id]) {
      raw = HAND[id];
      meta = { source: "hand" };
    } else {
      const g = generate(id, SPECS[id]);
      raw = g.raw;
      meta = { source: "generated", seed: g.seed };
      if (!g.inBand) console.warn(`level ${id}: wanted ${SPECS[id].band}, closest win rate ${g.winRate.toFixed(2)}`);
    }
    const file = join(OUT, `level-${String(id).padStart(2, "0")}.json`);
    writeFileSync(file, pretty({ schema: 2, id, world: worldOf(id), ...raw, meta }) + "\n");
  }
  report();
}
