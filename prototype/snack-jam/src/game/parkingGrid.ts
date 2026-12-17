import type { Facing, GateDef, TideDef, TruckState } from "./types";

export const DELTA: Record<Facing, { dx: number; dy: number }> = {
  N: { dx: 0, dy: -1 },
  S: { dx: 0, dy: 1 },
  E: { dx: 1, dy: 0 },
  W: { dx: -1, dy: 0 },
};

type Body = Pick<TruckState, "x" | "y" | "facing" | "length"> & { frozen?: number };

export type ExitBlock = "blocked" | "frozen" | "flooded" | "gated";

/** Cells a truck occupies: its front cell, then the body trailing behind it. */
export function truckCells(t: Body): { x: number; y: number }[] {
  const { dx, dy } = DELTA[t.facing];
  const cells = [{ x: t.x, y: t.y }];
  for (let k = 1; k < (t.length ?? 1); k++) cells.push({ x: t.x - dx * k, y: t.y - dy * k });
  return cells;
}

export class ParkingGrid {
  readonly width: number;
  readonly height: number;
  private blockers: Set<string>;
  private trucks: Map<string, Body>;
  private tide: TideDef | null;
  private gates: GateDef[];
  /** Trucks that have left the lot. Snow thaws and the tide turns on this count. */
  exits = 0;

  constructor(
    width: number,
    height: number,
    blockers: { x: number; y: number }[],
    trucks: (Body & { id: string })[],
    tide: TideDef | null = null,
    gates: GateDef[] = [],
  ) {
    this.gates = gates;
    this.width = width;
    this.height = height;
    this.tide = tide && tide.rows > 0 && tide.period > 0 ? tide : null;
    this.blockers = new Set(blockers.map((b) => `${b.x},${b.y}`));
    this.trucks = new Map(trucks.map((t) => [t.id, t]));
  }

  clone(): ParkingGrid {
    const g = new ParkingGrid(this.width, this.height, [], [], this.tide, this.gates);
    g.blockers = this.blockers; // never mutated
    g.trucks = new Map(this.trucks);
    g.exits = this.exits;
    return g;
  }

  /** Tide is out for the first `period` exits, in for the next `period`, and so on. */
  tideIn(): boolean {
    return !!this.tide && Math.floor(this.exits / this.tide.period) % 2 === 1;
  }

  /** Exits left until the tide turns, or null with no tide. */
  tideTurnsIn(): number | null {
    return this.tide ? this.tide.period - (this.exits % this.tide.period) : null;
  }

  isFlooded(_x: number, y: number): boolean {
    return this.tideIn() && y >= this.height - this.tide!.rows;
  }

  /** A gate is closed until `opens` trucks have left the lot. */
  gateClosed(x: number, y: number): boolean {
    return this.gates.some((g) => g.x === x && g.y === y && g.opens > this.exits);
  }

  /** Why a truck cannot leave right now, or null if it can. */
  exitBlock(id: string): ExitBlock | null {
    const t = this.trucks.get(id);
    if (!t) return "blocked";
    if ((t.frozen ?? 0) > this.exits) return "frozen";
    if (truckCells(t).some((c) => this.isFlooded(c.x, c.y))) return "flooded";
    // A truck drives straight along its facing; it exits if nothing is in the way before any grid edge.
    const { dx, dy } = DELTA[t.facing];
    for (let x = t.x + dx, y = t.y + dy; x >= 0 && y >= 0 && x < this.width && y < this.height; x += dx, y += dy) {
      if (this.isFlooded(x, y)) return "flooded";
      if (this.gateClosed(x, y)) return "gated";
      if (this.isOccupied(x, y, id)) return "blocked";
    }
    return null;
  }

  canExitToBay(id: string): boolean {
    return this.exitBlock(id) === null;
  }

  /** Ids of trucks still in the lot whose way out is clear. */
  movable(): string[] {
    return [...this.trucks.keys()].filter((id) => this.canExitToBay(id));
  }

  removeTruck(id: string): void {
    if (this.trucks.delete(id)) this.exits++;
  }

  isOccupied(x: number, y: number, ignoreId?: string): boolean {
    if (this.blockers.has(`${x},${y}`)) return true;
    for (const [id, t] of this.trucks) {
      if (id === ignoreId) continue;
      for (const c of truckCells(t)) if (c.x === x && c.y === y) return true;
    }
    return false;
  }
}
