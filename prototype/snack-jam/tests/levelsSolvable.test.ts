import { describe, expect, it } from "vitest";
import { randomWinRate } from "../src/game/difficulty";
import { GameController } from "../src/game/gameController";
import { solve } from "../src/game/solver";
import { LEVELS } from "../src/levels";

/** Random-play win rate each band must stay inside (generous: guards the curve, not exact tuning). */
const BAND_LIMITS: Record<string, [number, number]> = {
  tutorial: [0.45, 1],
  easy: [0.3, 0.9],
  medium: [0.08, 0.55],
  hard: [0.005, 0.2],
};

describe("levels", () => {
  it("has 60 levels numbered 1..60", () => {
    expect(LEVELS.map((l) => l.id)).toEqual(Array.from({ length: 60 }, (_, i) => i + 1));
  });

  it.each(LEVELS.map((l) => [l.id, l] as const))("level %i is solvable without boosters", (_, level) => {
    const taps = solve(GameController.fromLevel(level));
    expect(taps).not.toBeNull();
    const c = GameController.fromLevel(level);
    for (const id of taps!) expect(c.tapTruck(id).ok).toBe(true);
    expect(c.currentPhase).toBe("won");
  });

  it.each(LEVELS.map((l) => [l.id, l] as const))("level %i matches its difficulty band", (_, level) => {
    const [lo, hi] = BAND_LIMITS[level.band ?? ""];
    const rate = randomWinRate(level, 400, 99);
    expect(rate).toBeGreaterThanOrEqual(lo);
    expect(rate).toBeLessThanOrEqual(hi);
  });
});
