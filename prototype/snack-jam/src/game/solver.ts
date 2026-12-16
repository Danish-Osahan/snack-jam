import type { GameController } from "./gameController";

/**
 * Depth-first search for a winning tap order without boosters.
 * Returns the taps from the given position, [] if already won, or null if none was
 * found (truly unsolvable, or the node budget ran out).
 */
export function solve(start: GameController, maxNodes = 200_000): string[] | null {
  const seen = new Set<string>();
  let nodes = 0;
  const path: string[] = [];

  const visit = (c: GameController): boolean => {
    if (c.currentPhase === "won") return true;
    if (c.currentPhase === "lost" || ++nodes > maxNodes) return false;
    const key = c.stateKey();
    if (seen.has(key)) return false;
    seen.add(key);
    for (const id of c.legalTaps()) {
      const next = c.clone();
      next.tapTruck(id);
      path.push(id);
      if (visit(next)) return true;
      path.pop();
    }
    return false;
  };

  return visit(start.clone()) ? path : null;
}
