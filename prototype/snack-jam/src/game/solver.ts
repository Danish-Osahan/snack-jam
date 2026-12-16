import { serve, type CrowdState } from "./crowd";
import type { GameController } from "./gameController";

/**
 * Depth-first search for a winning tap order without boosters.
 * Returns the taps from the given position, [] if already won, or null if none was
 * found (truly unsolvable, or the node budget ran out).
 * With a crowd, taps are tried best-order-first: a tap whose departures serve the front customer
 * (VIP counts triple) beats one that sends nobody, which beats one that skips the front customer.
 * ponytail: greedy move ordering, not an optimal-tips search; the first winning line found is returned.
 */
export function solve(start: GameController, maxNodes = 200_000, crowd?: CrowdState): string[] | null {
  const seen = new Set<string>();
  let nodes = 0;
  const path: string[] = [];

  const visit = (c: GameController, cs?: CrowdState): boolean => {
    if (c.currentPhase === "won") return true;
    if (c.currentPhase === "lost" || ++nodes > maxNodes) return false;
    const key = c.stateKey();
    if (seen.has(key)) return false;
    seen.add(key);
    const moves = c.legalTaps().map((id) => {
      const next = c.clone();
      const { events } = next.tapTruck(id);
      if (!cs) return { id, next, cs, score: 0 };
      let state = cs;
      let score = 0;
      for (const e of events) {
        if (e.type !== "depart") continue;
        const color = c.getSnapshot().trucks.find((t) => t.id === e.truckId)!.color;
        const r = serve(state, color);
        state = r.state;
        score += r.result.match ? (r.result.vip ? 3 : 1) : -1;
      }
      return { id, next, cs: state, score };
    });
    if (cs) moves.sort((a, b) => b.score - a.score); // stable: ties keep the plain order
    for (const m of moves) {
      path.push(m.id);
      if (visit(m.next, m.cs)) return true;
      path.pop();
    }
    return false;
  };

  return visit(start.clone(), crowd) ? path : null;
}

/** Tips a tap line would earn from here (for picking the better hint). */
export function lineTips(start: GameController, crowd: CrowdState, taps: string[]): number {
  const c = start.clone();
  let cs = crowd;
  for (const id of taps) {
    const color = (tid: string) => c.getSnapshot().trucks.find((t) => t.id === tid)!.color;
    for (const e of c.tapTruck(id).events) if (e.type === "depart") cs = serve(cs, color(e.truckId)).state;
  }
  return cs.tips;
}

/** Hint line: the order-aware search or the plain one, whichever earns more tips. */
export function hintLine(start: GameController, crowd: CrowdState, maxNodes = 60_000): string[] | null {
  const lines = [solve(start, maxNodes, crowd), solve(start, maxNodes)].filter((l): l is string[] => !!l);
  if (lines.length === 0) return null;
  return lines.reduce((a, b) => (lineTips(start, crowd, b) > lineTips(start, crowd, a) ? b : a));
}
