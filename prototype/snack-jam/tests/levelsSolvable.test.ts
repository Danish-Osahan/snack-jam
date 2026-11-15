import { describe, expect, it } from "vitest";
import { GameController } from "../src/game/gameController";
import { getLevelById, LEVELS } from "../src/levels";
import type { LevelDef } from "../src/game/types";

describe("authored levels load", () => {
  it("has 15 levels", () => {
    expect(LEVELS).toHaveLength(15);
  });

  it("loads levels 1-15 without throw", () => {
    for (const l of LEVELS) {
      expect(getLevelById(l.id).id).toBe(l.id);
    }
  });
});

describe("known clears", () => {
  it("level 1", () => {
    const c = GameController.fromLevel(getLevelById(1));
    expect(c.tapTruck("truck-0").ok).toBe(true);
    expect(c.getSnapshot().phase).toBe("won");
  });

  it("level 7 needs extra bay", () => {
    const c = GameController.fromLevel(getLevelById(7));
    expect(c.tapTruck("truck-0").ok).toBe(true);
    // Without +Bay, blue would be forced onto bay 0 (empty) and soft-lock.
    expect(c.useExtraBay()).toBe(true);
    expect(c.tapTruck("truck-1").ok).toBe(true);
    expect(c.getSnapshot().phase).toBe("won");
  });

  it("level 7 loses if second truck deploys before Extra Bay", () => {
    const c = GameController.fromLevel(getLevelById(7));
    expect(c.tapTruck("truck-0").ok).toBe(true);
    expect(c.tapTruck("truck-1").ok).toBe(true);
    expect(c.getSnapshot().phase).toBe("lost");
  });
});

describe("BFS solvability", () => {
  it("levels 1-15 each have a winning action sequence", () => {
    for (let id = 1; id <= 15; id++) {
      expect(findWin(getLevelById(id)), `level ${id} unsolvable`).not.toBeNull();
    }
  });
});

type Action = string; // truck id or "EXTRA_BAY"

function findWin(level: LevelDef): Action[] | null {
  const queue: Action[][] = [[]];
  const seen = new Set<string>([snapKey(replay(level, []))]);

  while (queue.length > 0) {
    const actions = queue.shift()!;
    const c = replay(level, actions);
    const snap = c.getSnapshot();
    if (snap.phase === "won") return actions;
    if (snap.phase !== "playing") continue;

    const candidates: Action[] = [];
    if (snap.extraBayAvailable) candidates.push("EXTRA_BAY");
    for (const t of snap.trucks) {
      if (!t.departed && t.bayIndex === null) candidates.push(t.id);
    }

    for (const action of candidates) {
      const next = [...actions, action];
      const state = replay(level, next);
      const key = snapKey(state);
      if (seen.has(key)) continue;
      seen.add(key);
      queue.push(next);
    }
  }
  return null;
}

function replay(level: LevelDef, actions: Action[]): GameController {
  const c = GameController.fromLevel(level);
  for (const a of actions) {
    if (a === "EXTRA_BAY") c.useExtraBay();
    else c.tapTruck(a);
  }
  return c;
}

function snapKey(c: GameController): string {
  const s = c.getSnapshot();
  return JSON.stringify({
    phase: s.phase,
    bayCapacity: s.bayCapacity,
    extraBayAvailable: s.extraBayAvailable,
    trucks: s.trucks.map((t) => ({
      id: t.id,
      filled: t.filled,
      bayIndex: t.bayIndex,
      departed: t.departed,
    })),
    sand: s.sand,
  });
}
