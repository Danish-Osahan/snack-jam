import type { Facing, TruckState } from "./types";

const DELTA: Record<Facing, { dx: number; dy: number }> = {
  N: { dx: 0, dy: -1 },
  S: { dx: 0, dy: 1 },
  E: { dx: 1, dy: 0 },
  W: { dx: -1, dy: 0 },
};

export class ParkingGrid {
  readonly width: number;
  readonly height: number;
  private blockers: Set<string>;
  private trucks: Map<string, TruckState>;

  constructor(width: number, height: number, blockers: { x: number; y: number }[], trucks: TruckState[]) {
    this.width = width;
    this.height = height;
    this.blockers = new Set(blockers.map((b) => `${b.x},${b.y}`));
    this.trucks = new Map(trucks.map((t) => [t.id, { ...t }]));
  }

  getTruck(id: string): TruckState | undefined {
    return this.trucks.get(id);
  }

  listParkingTrucks(): TruckState[] {
    return [...this.trucks.values()].filter((t) => t.bayIndex === null && !t.departed);
  }

  canExitToBay(id: string): boolean {
    const t = this.trucks.get(id);
    if (!t || t.bayIndex !== null || t.departed) return false;
    const { dx, dy } = DELTA[t.facing];
    let x = t.x + dx;
    let y = t.y + dy;
    for (let i = 0; i < this.width * this.height + 2; i++) {
      if (y < 0) {
        return dy === -1 && dx === 0;
      }
      if (y >= this.height || x < 0 || x >= this.width) return false;
      if (this.isOccupied(x, y, id)) return false;
      x += dx;
      y += dy;
    }
    return false;
  }

  removeTruck(id: string): void {
    this.trucks.delete(id);
  }

  private isOccupied(x: number, y: number, ignoreId?: string): boolean {
    if (this.blockers.has(`${x},${y}`)) return true;
    for (const t of this.trucks.values()) {
      if (ignoreId && t.id === ignoreId) continue;
      if (t.bayIndex !== null || t.departed) continue;
      if (t.x === x && t.y === y) return true;
    }
    return false;
  }
}
