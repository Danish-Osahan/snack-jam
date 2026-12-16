export type IngredientColor = "red" | "blue" | "green" | "yellow" | "purple";
export type Facing = "N" | "E" | "S" | "W";

export interface TruckDef {
  x: number;
  y: number;
  facing: Facing;
  color: IngredientColor;
  capacity: number;
  /** Cells occupied along the facing axis. (x, y) is the front; the body trails behind. Default 1. */
  length?: 1 | 2;
}

export interface SandDef {
  width: number;
  /** Each column is bottom→top (index 0 = ground). */
  columns: IngredientColor[][];
}

export interface LevelDef {
  id: number;
  bays: number;
  gridWidth: number;
  gridHeight: number;
  trucks: TruckDef[];
  blockers: { x: number; y: number }[];
  sand: SandDef;
  tutorial: string | null;
  /** Difficulty band assigned by the generator. Display only. */
  band?: string;
}

export interface TruckState {
  id: string;
  x: number;
  y: number;
  facing: Facing;
  color: IngredientColor;
  capacity: number;
  length: 1 | 2;
  filled: number;
  bayIndex: number | null;
  departed: boolean;
}

export type GamePhase = "playing" | "won" | "lost";
