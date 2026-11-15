import { BayManager } from "./bayManager";
import { ExtraBayBooster } from "./booster";
import { ParkingGrid } from "./parkingGrid";
import { SandSim } from "./sandSim";
import { scoopFromColumn } from "./scoop";
import { evaluatePhase } from "./winLose";
import type { GamePhase, LevelDef, TruckState } from "./types";

export interface PublicSnapshot {
  phase: GamePhase;
  trucks: TruckState[];
  sand: ReturnType<SandSim["toColumns"]>;
  bayCapacity: number;
  bayOccupied: number;
  extraBayAvailable: boolean;
  tutorial: string | null;
  gridWidth: number;
  gridHeight: number;
  blockers: { x: number; y: number }[];
}

export class GameController {
  private level: LevelDef;
  private trucks: TruckState[];
  private parking: ParkingGrid;
  private bays: BayManager;
  private sand: SandSim;
  private booster: ExtraBayBooster;
  private phase: GamePhase = "playing";

  private constructor(level: LevelDef) {
    this.level = level;
    this.trucks = level.trucks.map((t, i) => ({
      id: `truck-${i}`,
      x: t.x,
      y: t.y,
      facing: t.facing,
      color: t.color,
      capacity: t.capacity,
      filled: 0,
      bayIndex: null,
      departed: false,
    }));
    this.parking = new ParkingGrid(level.gridWidth, level.gridHeight, level.blockers, this.trucks);
    this.bays = new BayManager(level.bays);
    this.sand = SandSim.fromColumns(level.sand.columns);
    this.booster = new ExtraBayBooster();
    this.refreshPhase();
  }

  static fromLevel(level: LevelDef): GameController {
    return new GameController(level);
  }

  tapTruck(id: string): { ok: boolean; reason?: string } {
    if (this.phase !== "playing") return { ok: false, reason: "not_playing" };
    const truck = this.trucks.find((t) => t.id === id);
    if (!truck || truck.departed || truck.bayIndex !== null) {
      return { ok: false, reason: "invalid_truck" };
    }
    if (!this.parking.canExitToBay(id)) return { ok: false, reason: "path_blocked" };
    const preferBay = this.preferredBayForColor(truck.color);
    const bay = this.bays.tryAssign(id, preferBay);
    if (bay === null) return { ok: false, reason: "bays_full" };

    truck.bayIndex = bay;
    this.parking.removeTruck(id);
    this.autoScoopAll();
    this.refreshPhase();
    return { ok: true };
  }

  /** Prefer a free bay whose sand column bottom matches the truck color. */
  private preferredBayForColor(color: TruckState["color"]): number | undefined {
    for (let i = 0; i < this.bays.capacity; i++) {
      if (!this.bays.isSlotFree(i)) continue;
      if (i < this.sand.width && this.sand.peekBottom(i) === color) return i;
    }
    return undefined;
  }

  useExtraBay(): boolean {
    if (this.phase !== "playing") return false;
    if (this.bays.capacity >= this.sand.width) return false;
    const ok = this.booster.use(this.bays);
    if (ok) this.refreshPhase();
    return ok;
  }

  private extraBayCanHelp(): boolean {
    return this.booster.canUse() && this.bays.capacity < this.sand.width;
  }

  getSnapshot(): PublicSnapshot {
    return {
      phase: this.phase,
      trucks: this.trucks.map((t) => ({ ...t })),
      sand: this.sand.toColumns(),
      bayCapacity: this.bays.capacity,
      bayOccupied: this.bays.occupiedCount(),
      extraBayAvailable: this.extraBayCanHelp(),
      tutorial: this.level.tutorial,
      gridWidth: this.level.gridWidth,
      gridHeight: this.level.gridHeight,
      blockers: [...this.level.blockers],
    };
  }

  private autoScoopAll(): void {
    let progressed = true;
    while (progressed) {
      progressed = false;
      for (const truck of this.trucks) {
        if (truck.departed || truck.bayIndex === null) continue;
        const remaining = truck.capacity - truck.filled;
        if (remaining <= 0) continue;
        const column = truck.bayIndex; // bay i → column i
        if (column >= this.sand.width) continue;
        const { scooped } = scoopFromColumn(this.sand, column, truck.color, remaining);
        if (scooped > 0) {
          truck.filled += scooped;
          progressed = true;
        }
        if (truck.filled >= truck.capacity) {
          this.bays.release(truck.bayIndex);
          truck.bayIndex = null;
          truck.departed = true;
          progressed = true;
        }
      }
      this.sand.settle();
    }
  }

  private refreshPhase(): void {
    const anyParkingCanExit = this.trucks.some(
      (t) => t.bayIndex === null && !t.departed && this.parking.canExitToBay(t.id),
    );
    const canDeploy = anyParkingCanExit && !this.bays.isFull();
    const anyBayCanScoop = this.trucks.some((t) => {
      if (t.departed || t.bayIndex === null) return false;
      const remaining = t.capacity - t.filled;
      if (remaining <= 0) return false;
      if (t.bayIndex >= this.sand.width) return false;
      return this.sand.peekBottom(t.bayIndex) === t.color;
    });
    // Extra Bay helps only when a path-clear truck is blocked by full bays
    // and the new bay would still map onto a sand column.
    const canUseExtraBay = this.extraBayCanHelp() && anyParkingCanExit && this.bays.isFull();
    this.phase = evaluatePhase({
      trucks: this.trucks,
      canDeploy,
      anyBayCanScoop,
      canUseExtraBay,
    });
  }
}
