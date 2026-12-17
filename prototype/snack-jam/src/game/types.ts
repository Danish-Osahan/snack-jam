export type IngredientColor = "red" | "blue" | "green" | "yellow" | "purple";
export type Facing = "N" | "E" | "S" | "W";

export interface TruckDef {
  x: number;
  y: number;
  facing: Facing;
  color: IngredientColor;
  capacity: number;
  /** Cells occupied along the facing axis. (x, y) is the front; the body trails behind. Default 1. */
  length?: number;
  /** Snowed in: cannot leave until this many trucks have left the lot. 0/absent = free. */
  frozen?: number;
  /** Mystery truck: its dish is hidden until its road out is clear. Display only; the rules ignore it. */
  hidden?: boolean;
}

/** Park twist: a barrier on an empty cell. It blocks the road until `opens` trucks have left the lot. */
export interface GateDef {
  x: number;
  y: number;
  opens: number;
}

/** Beach twist: the bottom `rows` rows flood while the tide is in. It turns every `period` trucks leaving the lot. */
export interface TideDef {
  rows: number;
  period: number;
}

export type World = "night" | "beach" | "snow" | "park";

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
  /** Look of the level. Display only; the rule twists are the fields below. */
  world?: World;
  tide?: TideDef;
  gates?: GateDef[];
  /**
   * Serving window: only the first `window` customers in the queue (crowd.ts startCrowd, seeded by the level id)
   * can be served. A full truck whose order is not among them waits in its bay. Absent = everyone can be served.
   */
  window?: number;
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
  length: number;
  frozen: number;
  hidden: boolean;
  filled: number;
  bayIndex: number | null;
  departed: boolean;
}

export type GamePhase = "playing" | "won" | "lost";
