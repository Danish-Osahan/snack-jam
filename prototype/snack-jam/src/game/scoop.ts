import type { SandSim } from "./sandSim";
import type { IngredientColor } from "./types";

export interface ScoopResult {
  scooped: number;
}

export function scoopFromColumn(
  sand: SandSim,
  column: number,
  color: IngredientColor,
  capacityRemaining: number,
): ScoopResult {
  if (capacityRemaining <= 0) return { scooped: 0 };
  const col = sand.getColumn(column);
  if (col.length === 0 || col[0] !== color) return { scooped: 0 };

  let run = 0;
  while (run < col.length && col[run] === color) run++;
  const take = Math.min(run, capacityRemaining);
  sand.removeBottom(column, take);
  return { scooped: take };
}
