import { GameController } from "./gameController";
import type { LevelDef } from "./types";

/** Small seeded PRNG (mulberry32) so difficulty numbers and generated levels are reproducible. */
export function rng(seed: number): () => number {
  let a = seed >>> 0;
  return () => {
    a = (a + 0x6d2b79f5) >>> 0;
    let t = a;
    t = Math.imul(t ^ (t >>> 15), t | 1);
    t ^= t + Math.imul(t ^ (t >>> 7), t | 61);
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

/**
 * Share of games won by a player who taps a random legal truck every move and never
 * uses a booster. 1 = cannot lose, near 0 = needs planning. See MASTER_PLAN §3.4.
 */
export function randomWinRate(level: LevelDef, runs = 1000, seed = 1): number {
  const random = rng(seed);
  let wins = 0;
  for (let i = 0; i < runs; i++) {
    const c = GameController.fromLevel(level);
    for (;;) {
      const taps = c.legalTaps();
      if (taps.length === 0) break;
      c.tapTruck(taps[Math.floor(random() * taps.length)]);
    }
    if (c.currentPhase === "won") wins++;
  }
  return wins / runs;
}

export function bandFor(winRate: number): "tutorial" | "easy" | "medium" | "hard" {
  if (winRate >= 0.8) return "tutorial";
  if (winRate >= 0.4) return "easy";
  if (winRate >= 0.15) return "medium";
  return "hard";
}
