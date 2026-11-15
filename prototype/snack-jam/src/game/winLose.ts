import type { GamePhase, TruckState } from "./types";

export interface PhaseInput {
  trucks: TruckState[];
  canDeploy: boolean;
  anyBayCanScoop: boolean;
  canUseExtraBay: boolean;
}

export function evaluatePhase(input: PhaseInput): GamePhase {
  if (input.trucks.every((t) => t.departed)) return "won";
  if (input.canDeploy || input.anyBayCanScoop || input.canUseExtraBay) return "playing";
  return "lost";
}
