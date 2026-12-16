import type { Facing, TruckState } from "./types";

export const DELTA: Record<Facing, { dx: number; dy: number }> = {
  N: { dx: 0, dy: -1 },
  S: { dx: 0, dy: 1 },
  E: { dx: 1, dy: 0 },
  W: { dx: -1, dy: 0 },
};

type Body = Pick<TruckState, "x" | "y" | "facing" | "length">;

/** Cells a truck occupies: its front cell, then the body trailing behind it. */
export function truckCells(t: Body): { x: number; y: number }[] {
  const { dx, dy } = DELTA[t.facing];
  const cells = [{ x: t.x, y: t.y }];
  if (t.length === 2) cells.push({ x: t.x - dx, y: t.y - dy });
  return cells;
}

export class ParkingGrid {
  readonly width: number;
  readonly height: number;
  private blockers: Set<string>;
  private trucks: Map<string, Body>;

  constructor(
    width: number,
    height: number,
    blockers: { x: number; y: number }[],
    trucks: (Body & { id: string })[],
  ) {
    this.width = width;
    this.height = height;
    this.blockers = new Set(blockers.map((b) => `${b.x},${b.y}`));
    this.trucks = new Map(trucks.map((t) => [t.id, t]));
  }

  clone(): ParkingGrid {
    const g = new ParkingGrid(this.width, this.height, [], []);
    g.blockers = this.blockers; // never mutated
    g.trucks = new Map(this.trucks);
    return g;
  }

  /** A truck drives straight along its facing; it exits if nothing is in the way before any grid edge. */
  canExitToBay(id: string): boolean {
    const t = this.trucks.get(id);
    if (!t) return false;
    const { dx, dy } = DELTA[t.facing];
    let x = t.x + dx;
    let y = t.y + dy;
    while (x >= 0 && y >= 0 && x < this.width && y < this.height) {
      if (this.isOccupied(x, y, id)) return false;
      x += dx;
      y += dy;
    }
    return true;
  }

  /** Ids of trucks still in the lot whose way out is clear. */
  movable(): string[] {
    return [...this.trucks.keys()].filter((id) => this.canExitToBay(id));
  }

  removeTruck(id: string): void {
    this.trucks.delete(id);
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
