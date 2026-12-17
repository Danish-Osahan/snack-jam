import { BayManager } from "./bayManager";
import { startCrowd } from "./crowd";
import { ExtraBayBooster } from "./booster";
import { ParkingGrid } from "./parkingGrid";
import { SandSim } from "./sandSim";
import { scoopFromColumn } from "./scoop";
import { evaluatePhase } from "./winLose";
import type { GamePhase, IngredientColor, LevelDef, TruckState } from "./types";

/** What happened during one accepted tap, in order. Views animate these; rules do not depend on them. */
export interface GameEvent {
  type: "park" | "scoop" | "depart";
  truckId: string;
  bay: number;
  /** Pile scooped from; only meaningful for "scoop". */
  pile: number;
  /** Cells taken; only meaningful for "scoop". */
  count: number;
}

const EXTRA_BAY = "+bay";
const REASONS = { blocked: "path_blocked", frozen: "snowed_in", flooded: "flooded", gated: "gate_closed" } as const;

export interface PublicSnapshot {
  phase: GamePhase;
  trucks: TruckState[];
  sand: ReturnType<SandSim["toColumns"]>;
  bayCapacity: number;
  bayOccupied: number;
  extraBayAvailable: boolean;
  canUndo: boolean;
  tutorial: string | null;
  band: string | null;
  gridWidth: number;
  gridHeight: number;
  blockers: { x: number; y: number }[];
  world: string;
  /** Rows flooded from the bottom when the tide is in; 0 = no tide in this level. */
  tideRows: number;
  tideIn: boolean;
  /** Trucks still to leave before the tide turns; null = no tide. */
  tideTurnsIn: number | null;
  gates: { x: number; y: number; opens: number }[];
  /** Trucks that have left the lot so far (snowed-in trucks compare against this). */
  exits: number;
  /** Customers who can be served right now (serving window); 0 = no window in this level. */
  window: number;
  /** Orders still waiting, front first (same order as crowd.ts). */
  queue: IngredientColor[];
}

/**
 * Rules v2 (docs/MASTER_PLAN.md §3):
 * - Bays are a shared buffer; a parked truck scoops its color from the bottom of ANY pile.
 * - A truck leaves the lot by driving straight along its facing off any grid edge.
 * - Lost when no truck can be deployed and Extra Bay cannot change that.
 * - Serving window (level.window): a full truck only leaves when its order is among the first `window`
 *   customers; otherwise it waits in its bay, and serving out of order can clog the bays.
 */
export class GameController {
  private level: LevelDef;
  private trucks: TruckState[];
  private parking: ParkingGrid;
  private bays: BayManager;
  private sand: SandSim;
  private booster: ExtraBayBooster;
  private phase: GamePhase = "playing";
  /** Orders still to serve, front first. Departures remove the first matching order. */
  private queue: IngredientColor[];
  /** Accepted actions (truck ids or EXTRA_BAY), replayed by undo(). */
  private history: string[] = [];

  private constructor(level: LevelDef) {
    this.level = level;
    this.trucks = level.trucks.map((t, i) => ({
      id: `truck-${i}`,
      x: t.x,
      y: t.y,
      facing: t.facing,
      color: t.color,
      capacity: t.capacity,
      length: t.length ?? 1,
      frozen: t.frozen ?? 0,
      hidden: t.hidden ?? false,
      filled: 0,
      bayIndex: null,
      departed: false,
    }));
    this.parking = new ParkingGrid(level.gridWidth, level.gridHeight, level.blockers, this.trucks, level.tide ?? null, level.gates ?? []);
    this.bays = new BayManager(level.bays);
    this.sand = SandSim.fromColumns(level.sand.columns);
    this.booster = new ExtraBayBooster();
    this.queue = startCrowd(level.trucks.map((t) => t.color), level.id).queue;
    this.refreshPhase();
  }

  static fromLevel(level: LevelDef): GameController {
    return new GameController(level);
  }

  /** Independent copy, for search (solver, hints). */
  clone(): GameController {
    const c = Object.create(GameController.prototype) as GameController;
    Object.assign(c, this);
    c.trucks = this.trucks.map((t) => ({ ...t }));
    c.parking = this.parking.clone();
    c.bays = this.bays.clone();
    c.sand = this.sand.clone();
    c.booster = this.booster.clone();
    c.history = [...this.history];
    c.queue = [...this.queue];
    return c;
  }

  get currentPhase(): GamePhase {
    return this.phase;
  }

  /** Truck ids a tap would accept right now. */
  legalTaps(): string[] {
    if (this.phase !== "playing" || this.bays.isFull()) return [];
    return this.parking.movable();
  }

  /** Compact identity of the position, for search de-duplication. */
  stateKey(): string {
    const trucks = this.trucks
      .map((t) => (t.departed ? "D" : t.bayIndex === null ? "P" : `B${t.bayIndex}.${t.filled}`))
      .join(",");
    const sand = this.sand
      .toColumns()
      .map((c) => c.map((x) => x[0]).join(""))
      .join("|");
    return `${trucks}/${this.bays.capacity}/${sand}`;
  }

  tapTruck(id: string): { ok: boolean; reason?: string; events: GameEvent[] } {
    const events: GameEvent[] = [];
    const fail = (reason: string) => ({ ok: false, reason, events });
    if (this.phase !== "playing") return fail("not_playing");
    const truck = this.trucks.find((t) => t.id === id);
    if (!truck || truck.departed || truck.bayIndex !== null) return fail("invalid_truck");
    const block = this.parking.exitBlock(id);
    if (block) return fail(REASONS[block]);
    const bay = this.bays.tryAssign(id);
    if (bay === null) return fail("bays_full");

    truck.bayIndex = bay;
    this.parking.removeTruck(id);
    events.push({ type: "park", truckId: id, bay, pile: -1, count: 0 });
    this.scoopAll(events);
    this.refreshPhase();
    this.history.push(id);
    return { ok: true, events };
  }

  /**
   * Step back one accepted action, including out of a lost state.
   * Rules are deterministic, so replaying the history is the whole implementation.
   */
  undo(): boolean {
    if (this.history.length === 0) return false;
    const fresh = new GameController(this.level);
    for (const action of this.history.slice(0, -1)) {
      if (action === EXTRA_BAY) fresh.useExtraBay();
      else fresh.tapTruck(action);
    }
    Object.assign(this, fresh);
    return true;
  }

  /** Once per level: one more bay. */
  useExtraBay(): boolean {
    if (this.phase !== "playing") return false;
    const ok = this.booster.use(this.bays);
    if (ok) {
      this.refreshPhase();
      this.history.push(EXTRA_BAY);
    }
    return ok;
  }

  getSnapshot(): PublicSnapshot {
    return {
      phase: this.phase,
      // A mystery truck shows its dish once nothing stands in its road (monotonic: trucks only leave, gates only open).
      trucks: this.trucks.map((t) => ({ ...t, hidden: t.hidden && !t.departed && t.bayIndex === null && this.roadShut(t.id) })),
      sand: this.sand.toColumns(),
      bayCapacity: this.bays.capacity,
      bayOccupied: this.bays.occupiedCount(),
      extraBayAvailable: this.booster.canUse(),
      canUndo: this.history.length > 0,
      tutorial: this.level.tutorial,
      band: this.level.band ?? null,
      gridWidth: this.level.gridWidth,
      gridHeight: this.level.gridHeight,
      blockers: [...this.level.blockers],
      world: this.level.world ?? "night",
      tideRows: this.level.tide?.rows ?? 0,
      tideIn: this.parking.tideIn(),
      tideTurnsIn: this.parking.tideTurnsIn(),
      gates: [...(this.level.gates ?? [])],
      exits: this.parking.exits,
      window: this.level.window ?? 0,
      queue: [...this.queue],
    };
  }

  /**
   * Repeat until nothing changes: each parked truck, in bay order, takes its color
   * from pile bottoms left to right; a full truck departs and frees its bay.
   */
  private scoopAll(events: GameEvent[]): void {
    let progressed = true;
    while (progressed) {
      progressed = false;
      for (const { bayIndex, truckId } of this.bays.listOccupied()) {
        const truck = this.trucks.find((t) => t.id === truckId)!;
        for (let pile = 0; pile < this.sand.width && truck.filled < truck.capacity; pile++) {
          const { scooped } = scoopFromColumn(this.sand, pile, truck.color, truck.capacity - truck.filled);
          if (scooped > 0) {
            truck.filled += scooped;
            events.push({ type: "scoop", truckId, bay: bayIndex, pile, count: scooped });
            progressed = true;
          }
        }
        if (truck.filled >= truck.capacity) {
          const order = this.queue.indexOf(truck.color);
          if (this.level.window !== undefined && (order < 0 || order >= this.level.window)) continue; // waits for its customer
          if (order >= 0) this.queue.splice(order, 1);
          this.bays.release(bayIndex);
          truck.bayIndex = null;
          truck.departed = true;
          events.push({ type: "depart", truckId, bay: bayIndex, pile: -1, count: 0 });
          progressed = true;
        }
      }
    }
  }

  private roadShut(id: string): boolean {
    const b = this.parking.exitBlock(id);
    return b === "blocked" || b === "gated";
  }

  private refreshPhase(): void {
    const anyCanExit = this.parking.movable().length > 0;
    this.phase = evaluatePhase({
      trucks: this.trucks,
      canDeploy: anyCanExit && !this.bays.isFull(),
      // scoopAll runs to a fixed point, so a parked truck never has a scoop pending.
      anyBayCanScoop: false,
      canUseExtraBay: this.booster.canUse() && anyCanExit && this.bays.isFull(),
    });
  }
}
