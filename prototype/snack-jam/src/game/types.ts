export type IngredientColor = "red" | "blue" | "green" | "yellow" | "purple";
export type Facing = "N" | "E" | "S" | "W";

export interface TruckDef {
  x: number;
  y: number;
  facing: Facing;
  color: IngredientColor;
  capacity: number;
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
}

export interface TruckState {
  id: string;
  x: number;
  y: number;
  facing: Facing;
  color: IngredientColor;
  capacity: number;
  filled: number;
  bayIndex: number | null;
  departed: boolean;
}

export type GamePhase = "playing" | "won" | "lost";
