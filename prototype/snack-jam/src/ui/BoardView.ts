import Phaser from "phaser";
import { GAME_WIDTH } from "../config";
import { INGREDIENT, UI } from "../colors";
import type { GameEvent, PublicSnapshot } from "../game/gameController";
import type { Facing, IngredientColor } from "../game/types";
import { button, label } from "./kit";
import { sfx } from "./sfx";
import { SiloSim } from "./sandGrains";

/** Trucks are drawn for a 56-unit cell and scaled to the level's actual cell size. */
const CELL = 56;
const GRID_TOP = 446;
const GRID_MAX_W = 344;
const GRID_MAX_H = 296;
const LANE_Y = 418;
const BAY_Y = 362;
const HOPPER_BOTTOM = 318;
const HOPPER_MAX_H = 244;
const PITCH = 28;
const ANGLE: Record<Facing, number> = { N: 0, E: 90, S: 180, W: -90 };

type Obj = Phaser.GameObjects.Container;

/** One shape per color so the board reads without relying on hue. */
function drawShape(g: Phaser.GameObjects.Graphics, color: IngredientColor, cx: number, cy: number, r: number) {
  const poly = (n: number, rot: number, inner = 1) => {
    const pts: Phaser.Types.Math.Vector2Like[] = [];
    const steps = inner === 1 ? n : n * 2;
    for (let i = 0; i < steps; i++) {
      const rad = inner !== 1 && i % 2 === 1 ? r * inner : r;
      const a = rot + (i * Math.PI * 2) / steps;
      pts.push({ x: cx + Math.cos(a) * rad, y: cy + Math.sin(a) * rad });
    }
    g.fillPoints(pts, true);
  };
  if (color === "red") g.fillCircle(cx, cy, r * 0.9);
  else if (color === "blue") poly(4, 0);
  else if (color === "green") poly(3, -Math.PI / 2);
  else if (color === "yellow") poly(4, Math.PI / 4);
  else poly(5, -Math.PI / 2, 0.45);
}

function darker(color: number): number {
  return Phaser.Display.Color.ValueToColor(color).darken(22).color;
}

export function makeTruck(
  scene: Phaser.Scene,
  x: number,
  y: number,
  color: IngredientColor,
  filled: number,
  capacity: number,
  length = 1,
  hidden = false,
): Obj {
  const W = 42;
  // Origin is the centre of the front cell; a long truck's body trails behind (+y when facing north).
  const H = 50 + (length - 1) * CELL;
  const col = hidden ? 0x9a93a8 : INGREDIENT[color]; // mystery truck: grey tarp until its road is clear
  const g = scene.add.graphics();
  g.fillStyle(0x000000, 0.25).fillRoundedRect(-W / 2 + 2, -20, W, H, 9);
  g.fillStyle(0x20232b);
  for (const wx of [-W / 2 - 3, W / 2 - 3]) {
    g.fillRoundedRect(wx, -18, 6, 11, 2);
    g.fillRoundedRect(wx, -25 + H - 16, 6, 11, 2);
  }
  g.fillStyle(col).fillRoundedRect(-W / 2, -25, W, H, 9);
  g.fillStyle(darker(col)).fillRoundedRect(-W / 2, -25, W, 16, { tl: 9, tr: 9, bl: 0, br: 0 });
  // Arrow on the cab: the way this truck drives.
  g.fillStyle(0xffffff).fillTriangle(0, -24, -9, -12, 9, -12);
  g.fillStyle(0xffffff, 0.94).fillRoundedRect(-W / 2 + 5, -6, W - 10, H - 24, 6);
  // Graphics has no size of its own; give it the truck's outline as the tap target.
  g.setInteractive(new Phaser.Geom.Rectangle(-W / 2 - 4, -28, W + 8, H + 6), Phaser.Geom.Rectangle.Contains);
  g.disableInteractive();

  const pips = scene.add.graphics();
  // Load level rises in the window; pips keep the exact count. `n` may be fractional mid-pour.
  const setFill = (n: number) => {
    pips.clear();
    const winH = H - 24;
    const h = winH * Math.min(1, n / capacity);
    if (h > 1) pips.fillStyle(col, 0.5).fillRoundedRect(-W / 2 + 5, -6 + winH - h, W - 10, h, Math.min(6, h / 2));
    pips.fillStyle(col);
    drawShape(pips, color, 0, 2, 6);
    const perRow = Math.min(capacity, 4);
    for (let i = 0; i < capacity; i++) {
      pips.fillStyle(i < Math.floor(n + 1e-6) ? darker(col) : 0xcdd2dc);
      pips.fillCircle(((i % perRow) - (perRow - 1) / 2) * 8, 15 + Math.floor(i / perRow) * 9, 3);
    }
  };
  setFill(filled);

  const c = scene.add.container(x, y, [g, pips]);
  c.setData({ setFill, filled, body: g, length, color });
  return c;
}

/** Sand is simulated as square grains of this many logical units, in silos this many grains wide. */
const GRAIN = 2;
const SILO_COLS = 26;
/** Grains poured out of a silo per frame. */
const DRAIN_PER_TICK = 14;

/** Parked long trucks are shrunk so they fit a bay. */
const parkedScale = (truck: Obj) => (truck.getData("length") >= 2 ? 0.62 : 1);
const parkedY = (truck: Obj) => (truck.getData("length") >= 2 ? BAY_Y - 17 : BAY_Y);

export class BoardView {
  readonly root: Obj;
  private trucks = new Map<string, Obj>();
  readonly sims: SiloSim[] = [];
  private silos: { tex: Phaser.Textures.CanvasTexture; pixels: ImageData; icons: Phaser.GameObjects.Graphics }[] = [];
  /** Called with the number of grains a silo poured out this frame, while a scoop animates. */
  private pour = new Map<number, (n: number) => void>();
  private pileX: (i: number) => number;
  private bayX: (i: number) => number;
  private pitch: number;
  private cell: number;
  private grid: { left: number; right: number; bottom: number };

  constructor(
    private scene: Phaser.Scene,
    snap: PublicSnapshot,
    handlers: { onTapTruck: (id: string) => void; onExtraBay: () => void },
    prev: SiloSim[] = [],
  ) {
    this.root = scene.add.container(0, 0);
    const centred = (count: number, step: number) => (i: number) =>
      GAME_WIDTH / 2 + (i - (count - 1) / 2) * step;
    const piles = snap.sand.length;
    this.pileX = centred(piles, Math.min(74, (GAME_WIDTH - 20) / piles));
    const slots = snap.bayCapacity + (snap.extraBayAvailable ? 1 : 0);
    this.bayX = centred(slots, Math.min(66, (GAME_WIDTH - 20) / slots));

    const tallest = Math.max(1, ...snap.sand.map((c) => c.length));
    this.pitch = Math.min(PITCH, HOPPER_MAX_H / tallest);
    const hopperH = Math.max(6 * PITCH, tallest * this.pitch) + 18;

    this.cell = Math.min(CELL, GRID_MAX_W / snap.gridWidth, GRID_MAX_H / snap.gridHeight);
    const cell = this.cell;
    const left = GAME_WIDTH / 2 - (snap.gridWidth * cell) / 2;
    this.grid = { left, right: left + snap.gridWidth * cell, bottom: GRID_TOP + snap.gridHeight * cell };

    const g = scene.add.graphics();
    this.root.add(g);

    for (let i = 0; i < piles; i++) {
      const x = this.pileX(i);
      // Glass silo with a spout; sand shows through.
      const silo = { tl: 12, tr: 12, bl: 3, br: 3 };
      g.fillStyle(0x8a6f45).fillRect(x - 9, HOPPER_BOTTOM + 3, 18, 9);
      g.fillStyle(0xdff1f7, 0.75).fillRoundedRect(x - 29, HOPPER_BOTTOM + 4 - hopperH, 58, hopperH, silo);
      g.lineStyle(2.5, 0xb89b68).strokeRoundedRect(x - 29, HOPPER_BOTTOM + 4 - hopperH, 58, hopperH, silo);
    }
    for (let i = 0; i < snap.bayCapacity; i++) {
      const x = this.bayX(i);
      g.fillStyle(UI.bay).fillRoundedRect(x - 28, BAY_Y - 31, 56, 62, 10);
      g.lineStyle(2, 0xffffff, 0.55).strokeRoundedRect(x - 28, BAY_Y - 31, 56, 62, 10);
    }
    if (snap.extraBayAvailable) {
      this.root.add(
        button(scene, this.bayX(snap.bayCapacity), BAY_Y, 56, 58, "+ Bay", UI.good, handlers.onExtraBay, 14),
      );
    }

    // dashed lane line between bays and lot
    g.fillStyle(0xffffff, 0.35);
    for (let x = 12; x < GAME_WIDTH; x += 28) g.fillRect(x, LANE_Y - 1, 14, 3);

    for (let y = 0; y < snap.gridHeight; y++) {
      for (let x = 0; x < snap.gridWidth; x++) {
        g.fillStyle(UI.slot).fillRoundedRect(left + x * cell + 2, GRID_TOP + y * cell + 2, cell - 4, cell - 4, 7);
      }
    }
    if (snap.tideRows > 0) {
      // Beach: the bottom rows are water while the tide is in, a wet band while it is out.
      const top = GRID_TOP + (snap.gridHeight - snap.tideRows) * cell;
      g.fillStyle(0x4fc3d9, snap.tideIn ? 0.85 : 0.22).fillRoundedRect(left, top, snap.gridWidth * cell, snap.tideRows * cell, 8);
      const label = snap.tideIn ? `Tide out in ${snap.tideTurnsIn}` : `Tide in after ${snap.tideTurnsIn}`;
      this.root.add(
        scene.add
          .text(GAME_WIDTH / 2, GRID_TOP + snap.gridHeight * cell + 14, `🌊 ${label}`, { fontSize: "14px", color: "#ffffff" })
          .setOrigin(0.5, 0),
      );
    }
    const k = cell / CELL;
    for (const gate of snap.gates) {
      // Park: a striped barrier with how many more trucks must leave; gone once open.
      const left2 = gate.opens - snap.exits;
      if (left2 <= 0) continue;
      const cx = left + gate.x * cell + cell / 2;
      const cy = GRID_TOP + gate.y * cell + cell / 2;
      g.fillStyle(0xe8453c).fillRoundedRect(cx - cell * 0.42, cy - 6 * k, cell * 0.84, 12 * k, 4);
      g.fillStyle(0xffffff).fillRect(cx - 4 * k, cy - 6 * k, 8 * k, 12 * k);
      this.root.add(scene.add.text(cx, cy - 16 * k, String(left2), { fontSize: `${Math.round(15 * k)}px`, color: "#2a1e3d", fontStyle: "bold" }).setOrigin(0.5));
    }
    for (const b of snap.blockers) {
      const cx = left + b.x * cell + cell / 2;
      const cy = GRID_TOP + b.y * cell + cell / 2;
      const h = 20 * k;
      g.fillStyle(0x000000, 0.25).fillRoundedRect(cx - h + 1, cy - h + 4, h * 2, h * 2, 6);
      g.fillStyle(0xc98b4f).fillRoundedRect(cx - h, cy - h, h * 2, h * 2, 6);
      g.lineStyle(3, 0x8a5a2b).strokeRoundedRect(cx - h, cy - h, h * 2, h * 2, 6);
      g.lineBetween(cx - h * 0.7, cy - h * 0.7, cx + h * 0.7, cy + h * 0.7);
      g.lineBetween(cx + h * 0.7, cy - h * 0.7, cx - h * 0.7, cy + h * 0.7);
    }

    // Keep a silo's simulated sand across redraws while its contents still match, so poured
    // layers keep their settled shape instead of snapping back to flat bands.
    const rowsPerUnit = Math.max(4, Math.round(this.pitch / GRAIN));
    const rows = tallest * rowsPerUnit + 4;
    snap.sand.forEach((column, i) => {
      const old = prev[i];
      const same =
        old?.rows === rows && old.units.length === column.length && old.units.every((u, n) => u.color === column[n]);
      const sim = same ? old : new SiloSim(SILO_COLS, rows, column, rowsPerUnit);
      this.sims[i] = sim;
      const key = `silo-${i}`;
      if (scene.textures.exists(key)) scene.textures.remove(key);
      const tex = scene.textures.createCanvas(key, SILO_COLS, rows)!;
      tex.setFilter(Phaser.Textures.FilterMode.NEAREST);
      const image = scene.add
        .image(this.pileX(i), HOPPER_BOTTOM, key)
        .setOrigin(0.5, 1)
        .setDisplaySize(SILO_COLS * GRAIN, rows * GRAIN);
      const icons = scene.add.graphics();
      this.root.add([image, icons]);
      this.silos[i] = { tex, pixels: tex.getContext().getImageData(0, 0, SILO_COLS, rows), icons };
      this.paint(i);
    });
    scene.events.on("update", this.tick);
    this.root.once(Phaser.GameObjects.Events.DESTROY, () => scene.events.off("update", this.tick));
    const glass = scene.add.graphics();
    this.root.add(glass);
    for (let i = 0; i < piles; i++) {
      // Round the silo: highlight on the left, shade on the right.
      glass.fillStyle(0xffffff, 0.25).fillRoundedRect(this.pileX(i) - 23, HOPPER_BOTTOM - hopperH + 16, 5, hopperH - 24, 2);
      glass.fillStyle(0x000000, 0.08).fillRect(this.pileX(i) + 20, HOPPER_BOTTOM - hopperH + 16, 7, hopperH - 15);
    }

    for (const t of snap.trucks) {
      if (t.departed) continue;
      let truck: Obj;
      if (t.bayIndex !== null) {
        truck = makeTruck(scene, this.bayX(t.bayIndex), 0, t.color, t.filled, t.capacity, t.length);
        truck.setY(parkedY(truck)).setScale(parkedScale(truck));
      } else {
        truck = makeTruck(
          scene,
          left + t.x * cell + cell / 2,
          GRID_TOP + t.y * cell + cell / 2,
          t.color,
          t.filled,
          t.capacity,
          t.length,
          t.hidden,
        );
        truck.setAngle(ANGLE[t.facing]).setScale(k);
        const body = truck.getData("body") as Phaser.GameObjects.Graphics;
        body.setInteractive({ useHandCursor: true });
        body.on("pointerup", () => handlers.onTapTruck(t.id));
        const left2 = t.frozen - snap.exits;
        if (left2 > 0) {
          // Snow: a white cover and how many more trucks must leave first.
          const snow = scene.add.graphics();
          snow.fillStyle(0xffffff, 0.75).fillCircle(0, 0, 15 * k);
          const n = scene.add.text(0, 0, String(left2), { fontSize: `${Math.round(16 * k)}px`, color: "#2a1e3d", fontStyle: "bold" }).setOrigin(0.5);
          const front = { x: left + t.x * cell + cell / 2, y: GRID_TOP + t.y * cell + cell / 2 };
          this.root.add(truck);
          this.root.add(scene.add.container(front.x, front.y, [snow, n]));
          this.trucks.set(t.id, truck);
          continue;
        }
      }
      this.trucks.set(t.id, truck);
      this.root.add(truck);
    }
  }

  /** Every frame: advance each moving silo, report poured grains, repaint. */
  private tick = () => {
    this.sims.forEach((sim, i) => {
      if (!sim.active) return;
      const poured = sim.step(DRAIN_PER_TICK);
      sim.step(0);
      if (poured) this.pour.get(i)?.(poured);
      this.paint(i);
    });
  };

  private paint(i: number): void {
    const sim = this.sims[i];
    const { tex, pixels, icons } = this.silos[i];
    sim.render(pixels.data, (c) => INGREDIENT[c]);
    tex.getContext().putImageData(pixels, 0, 0);
    tex.refresh();
    icons.clear().fillStyle(0xffffff, 0.92);
    const left = this.pileX(i) - (sim.cols * GRAIN) / 2;
    for (const u of sim.centroids()) {
      drawShape(icons, u.color, left + (u.x + 0.5) * GRAIN, HOPPER_BOTTOM - (u.y + 0.5) * GRAIN, 4.5);
    }
  }

  /** One grain flies from a silo's spout into the truck below. */
  private flyGrain(px: number, bx: number, color: number): Promise<void> {
    const grain = this.scene.add.circle(px + Phaser.Math.Between(-4, 4), HOPPER_BOTTOM + 10, Phaser.Math.FloatBetween(1.4, 2.4), color);
    this.root.add(grain);
    const dur = 220 + Phaser.Math.Between(0, 80);
    this.scene.tweens.add({ targets: grain, x: bx + Phaser.Math.Between(-9, 9), duration: dur, ease: "Sine.easeOut" });
    return this.tween(grain, { y: BAY_Y - 4 }, dur, "Quad.easeIn").then(() => grain.destroy());
  }

  private tween(targets: object, props: object, duration: number, ease = "Sine.easeInOut"): Promise<void> {
    return new Promise((resolve) => {
      this.scene.tweens.add({ targets, ...props, duration, ease, onComplete: () => resolve() });
    });
  }

  private wait(ms: number): Promise<void> {
    return new Promise((resolve) => this.scene.time.delayedCall(ms, resolve));
  }

  /** A dot that flies out and fades: exhaust puff, sparkle. */
  private puff(x: number, y: number, color: number, alpha: number, to: object, duration: number): void {
    const dot = this.scene.add.circle(x, y, 3, color, alpha);
    this.root.add(dot);
    this.scene.tweens.add({ targets: dot, alpha: 0, ...to, duration, onComplete: () => dot.destroy() });
  }

  /** Drive through the points in straight segments, nose first, trailing exhaust. */
  private async drive(truck: Obj, points: [number, number][]): Promise<void> {
    sfx.drive();
    for (const [x, y] of points) {
      const dx = x - truck.x;
      const dy = y - truck.y;
      const dist = Math.abs(dx) + Math.abs(dy);
      if (dist < 1) continue;
      const across = Math.abs(dx) > Math.abs(dy);
      truck.setAngle(across ? (dx > 0 ? 90 : -90) : dy > 0 ? 180 : 0);
      const tail = 24 * truck.scaleY;
      const tx = across ? -Math.sign(dx) * tail : 0;
      const ty = across ? 0 : -Math.sign(dy) * tail;
      const exhaust = this.scene.time.addEvent({
        delay: 70,
        loop: true,
        callback: () => this.puff(truck.x + tx, truck.y + ty, 0xffffff, 0.5, { scale: 2.4 }, 320),
      });
      await this.tween(truck, { x, y }, 50 + dist * 0.9, "Linear");
      exhaust.remove();
    }
  }

  /** Tap refused: honk and wiggle the truck. */
  reject(id: string): void {
    sfx.honk();
    const truck = this.trucks.get(id);
    if (!truck || this.scene.tweens.isTweening(truck)) return;
    this.scene.tweens.add({ targets: truck, x: truck.x + 5, duration: 45, yoyo: true, repeat: 2 });
  }

  /** Point at the truck to tap next. */
  hint(id: string): void {
    const truck = this.trucks.get(id);
    if (!truck || this.scene.tweens.isTweening(truck)) return;
    this.root.bringToTop(truck);
    const ring = this.scene.add.circle(truck.x, truck.y, 34 * truck.scale, 0xffffff, 0).setStrokeStyle(4, 0xffe066);
    this.root.add(ring);
    this.scene.tweens.add({ targets: ring, scale: 1.5, alpha: 0, duration: 520, repeat: 2, onComplete: () => ring.destroy() });
    this.scene.tweens.add({ targets: truck, scale: truck.scale * 1.18, duration: 260, yoyo: true, repeat: 2 });
  }

  /** Animate the events of one accepted tap. Caller redraws from the snapshot afterwards. */
  async play(events: GameEvent[]): Promise<void> {
    const margin = 24;
    const clampX = (x: number) => Phaser.Math.Clamp(x, 22, GAME_WIDTH - 22);
    let poured = 0;
    let departed = 0;
    for (const e of events) {
      const truck = this.trucks.get(e.truckId);
      if (!truck) continue;
      const bx = this.bayX(e.bay);
      if (e.type === "park") {
        (truck.getData("body") as Phaser.GameObjects.Graphics).disableInteractive();
        this.root.bringToTop(truck);
        // Leave the lot in the facing direction, go round the outside to the lane, then into the bay.
        const { left, right, bottom } = this.grid;
        const side = clampX(truck.x < GAME_WIDTH / 2 ? left - margin : right + margin);
        const out: [number, number][] =
          truck.angle === 0
            ? []
            : truck.angle === 90
              ? [[clampX(right + margin), truck.y]]
              : truck.angle === -90
                ? [[clampX(left - margin), truck.y]]
                : [[truck.x, bottom + margin], [side, bottom + margin]];
        const last = out.length ? out[out.length - 1][0] : truck.x;
        await this.drive(truck, [...out, [last, LANE_Y], [bx, LANE_Y]]);
        truck.setAngle(0);
        await this.tween(truck, { y: parkedY(truck), scale: parkedScale(truck) }, 140, "Back.easeOut");
        sfx.park();
      } else if (e.type === "scoop") {
        // The silo pours its bottom units out of the spout; grains stream into the truck.
        const sim = this.sims[e.pile];
        const base = parkedScale(truck);
        const px = this.pileX(e.pile);
        const setFill = truck.getData("setFill") as (n: number) => void;
        const start = truck.getData("filled") as number;
        const color = INGREDIENT[truck.getData("color") as IngredientColor];
        const sizes = sim.drain(e.count).map((id) => sim.count(id));
        const total = sizes.reduce((a, b) => a + b, 0);
        const rock = this.scene.tweens.add({
          targets: truck,
          angle: { from: -3, to: 3 },
          duration: 70,
          yoyo: true,
          repeat: -1,
        });
        const streams: Promise<void>[] = [];
        if (total > 0) {
          let removed = 0;
          let unit = 0;
          let next = 0;
          await new Promise<void>((resolve) => {
            this.pour.set(e.pile, (n) => {
              removed += n;
              while (unit < sizes.length && removed > next) {
                sfx.pour(poured++);
                this.scene.tweens.add({ targets: truck, scaleX: base * 1.1, scaleY: base * 0.93, duration: 60, yoyo: true });
                next += sizes[unit++];
              }
              setFill(start + (e.count * removed) / total);
              for (let k = 0; k < n; k++) if (Math.random() < 0.3) streams.push(this.flyGrain(px, bx, color));
              if (removed >= total) resolve();
            });
          });
          this.pour.delete(e.pile);
        }
        await Promise.all(streams);
        rock.stop();
        truck.setAngle(0).setData("filled", start + e.count);
        setFill(start + e.count);
        await this.tween(truck, { scale: base }, 80);
      } else {
        // Order complete: pop, sparkle, then drive off.
        sfx.depart();
        const color = INGREDIENT[truck.getData("color") as IngredientColor];
        for (let k = 0; k < 10; k++) {
          const a = (k / 10) * Math.PI * 2;
          this.puff(truck.x, truck.y, k % 2 ? 0xffffff : color, 1, { x: truck.x + Math.cos(a) * 34, y: truck.y + Math.sin(a) * 34 }, 340);
        }
        if (++departed > 1) {
          const combo = label(this.scene, truck.x, BAY_Y - 44, `Combo x${departed}`, 18, UI.white, {
            stroke: "#20232b",
            strokeThickness: 4,
          });
          this.root.add(combo);
          this.scene.tweens.add({ targets: combo, y: combo.y - 26, alpha: 0, delay: 350, duration: 400, onComplete: () => combo.destroy() });
        }
        await this.tween(truck, { scale: truck.scale * 1.18, yoyo: true }, 110);
        await this.drive(truck, [[truck.x, LANE_Y], [GAME_WIDTH + 80, LANE_Y]]);
        truck.destroy();
        this.trucks.delete(e.truckId);
      }
    }
  }
}
