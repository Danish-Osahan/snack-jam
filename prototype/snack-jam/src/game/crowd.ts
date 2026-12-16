import type { IngredientColor } from "./types";

/**
 * The festival crowd. One customer per truck, queued in a fixed order per level.
 * Every departing truck serves one customer, so the queue is always empty on a win.
 * Serving the customer at the front of the queue is a "match": bigger tip, crowd mood rises.
 * Serving someone further back still counts, but the front customer grumbles and mood drops.
 * Levels with 5+ trucks hide one VIP food critic in the queue (fixed spot per level): served at the
 * front they tip triple; skipped while at the front they cost 2 mood instead of 1.
 * The crowd never decides a win or a loss; it only scores tips. Rules stay solver-safe.
 */
export const MAX_MOOD = 5;
export const VIP_MULT = 3;

export interface CrowdState {
  queue: IngredientColor[];
  /** Parallel to queue: true for the VIP. */
  vip: boolean[];
  mood: number;
  tips: number;
  streak: number;
}

export type ServeResult = { match: boolean; index: number; tip: number; vip: boolean; skippedVip: boolean };

/** Small deterministic PRNG so a level always queues the same way (replays and undo agree). */
function mulberry32(seed: number) {
  return () => {
    seed = (seed + 0x6d2b79f5) | 0;
    let t = Math.imul(seed ^ (seed >>> 15), 1 | seed);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

export function startCrowd(truckColors: IngredientColor[], seed: number): CrowdState {
  const queue = [...truckColors];
  const rand = mulberry32(seed);
  for (let i = queue.length - 1; i > 0; i--) {
    const j = Math.floor(rand() * (i + 1));
    [queue[i], queue[j]] = [queue[j], queue[i]];
  }
  const vip = queue.map(() => false);
  if (queue.length >= 5) vip[2 + Math.floor(rand() * Math.min(3, queue.length - 2))] = true;
  return { queue, vip, mood: 2, tips: 0, streak: 0 };
}

/** A truck of `color` drove off: serve the first customer who ordered it. */
export function serve(state: CrowdState, color: IngredientColor): { state: CrowdState; result: ServeResult } {
  const index = state.queue.indexOf(color);
  if (index < 0) return { state, result: { match: false, index: -1, tip: 0, vip: false, skippedVip: false } };
  const match = index === 0;
  const vip = state.vip[index];
  const skippedVip = !match && state.vip[0];
  const mood = Math.max(0, Math.min(MAX_MOOD, state.mood + (match ? 1 : skippedVip ? -2 : -1)));
  const streak = match ? state.streak + 1 : 0;
  // A full-mood crowd tips double: the "festival rush". A VIP served on time tips triple on top.
  const tip = match ? (2 + mood) * (mood === MAX_MOOD ? 2 : 1) * (vip ? VIP_MULT : 1) : 1;
  const keep = (_: unknown, i: number) => i !== index;
  return {
    state: { queue: state.queue.filter(keep), vip: state.vip.filter(keep), mood, tips: state.tips + tip, streak },
    result: { match, index, tip, vip, skippedVip },
  };
}

/** Rebuild the crowd from the departures so far (used after undo). */
export function replayCrowd(start: CrowdState, departed: IngredientColor[]): CrowdState {
  return departed.reduce((s, c) => serve(s, c).state, start);
}
