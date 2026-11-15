import type { GamePhase, TruckState } from "./types";

export interface PhaseInput {
  trucks: TruckState[];
  baysFull: boolean;
  anyParkingCanExit: boolean;
  anyBayCanScoop: boolean;
}

export function evaluatePhase(input: PhaseInput): GamePhase {
  if (input.trucks.every((t) => t.departed)) return "won";
  if (input.anyParkingCanExit || input.anyBayCanScoop) return "playing";
  return "lost";
}
