import Phaser from "phaser";
import { GAME_WIDTH } from "../config";
import { INGREDIENT } from "../colors";
import { MAX_MOOD, type CrowdState, type ServeResult } from "../game/crowd";
import type { IngredientColor } from "../game/types";
import { FONT, label } from "./kit";
import { sfx } from "./sfx";

const SKIN = [0xf1c27d, 0xc68642, 0x8d5524, 0xffdbac, 0xe0ac69, 0x5c3a21];
const HAIR = [0x2b1b12, 0x5a3a22, 0x111111, 0xc98b3c, 0x7a2e1e];
const SHIRT = [0xff8c42, 0x4ecdc4, 0xf7d6e0, 0x6c5ce7, 0xffd166, 0x06d6a0, 0xef8354];
const STEP = 24;
const GOLD = 0xe8b84a;

type Face = "happy" | "excited" | "impatient" | "sad" | "oh";
type Arms = "down" | "up" | "wave" | "hips";

interface Person {
  root: Phaser.GameObjects.Container;
  body: Phaser.GameObjects.Container;
  face: Phaser.GameObjects.Graphics;
  arms: Phaser.GameObjects.Graphics;
  bubble?: Phaser.GameObjects.Container;
  /** The bubble was built as the big NEXT bubble (true) or a small one. */
  bubbleFront?: boolean;
  color: IngredientColor;
  vip: boolean;
  shirt: number;
  skin: number;
}

const pastel = (c: number) => Phaser.Display.Color.IntegerToColor(c).lighten(28).color;

/**
 * The hungry crowd queued beside the serving trays. View only: it reads CrowdState and reacts to
 * serves, rejects, idling and the end of the level. Lives outside GameScene's redrawn layer so its
 * animations survive board redraws.
 */
export class CrowdView {
  readonly root: Phaser.GameObjects.Container;
  private people: Person[] = [];
  private meter: Phaser.GameObjects.Container;
  private pips: Phaser.GameObjects.Graphics;
  private tipsText: Phaser.GameObjects.Text;
  private idle?: Phaser.Time.TimerEvent;
  private x0: number;
  private dir: 1 | -1;
  private visible: number;
  private scale: number;
  private step: number;
  private feetY: number;
  /** Short strip: the order bubble sits beside the front customer instead of above. */
  private bubbleBeside = false;
  private state!: CrowdState;
  private born = 0;

  constructor(
    private scene: Phaser.Scene,
    state: CrowdState,
    place: { plazaTop: number; plazaBottom: number; bays: { left: number; right: number } },
  ) {
    this.root = scene.add.container(0, 0);
    const plaza = place.plazaBottom - place.plazaTop;
    if (plaza >= 40) {
      // Strip under the lot: queue left to right, front customer on the left.
      this.scale = Math.max(0.85, Math.min(1.8, plaza / 66));
      this.bubbleBeside = plaza < 96;
      this.dir = 1;
      this.x0 = 40;
      this.feetY = place.plazaBottom - 6;
    } else {
      // Tall lot: queue beside the serving trays on the roomier side.
      const { left, right } = place.bays;
      this.scale = 1.15;
      this.dir = GAME_WIDTH - right >= left ? 1 : -1;
      this.x0 = this.dir === 1 ? right + 16 : left - 16;
      this.feetY = 394;
    }
    this.step = STEP * this.scale;
    const room = this.dir === 1 ? GAME_WIDTH - this.x0 : this.x0;
    this.visible = Math.max(1, Math.floor((room - 12) / this.step) + 1);

    this.pips = scene.add.graphics();
    // Header, top right: mood pips over the tips count.
    this.tipsText = label(scene, 0, 16, "", 13, "#2b2d42").setOrigin(1, 0.5);
    this.meter = scene.add.container(GAME_WIDTH - 16, 30, [this.pips, this.tipsText]);
    this.root.add(this.meter);
    this.reset(state);
  }

  /** Rebuild instantly (level start, undo). */
  reset(state: CrowdState) {
    this.state = state;
    for (const p of this.people) p.root.destroy();
    this.people = state.queue.map((c, i) => this.makePerson(c, state.vip[i]));
    this.people.forEach((p, i) => p.root.setPosition(this.slotX(i), this.feetY).setAlpha(i < this.visible ? 1 : 0));
    this.refreshFaces();
    this.drawMeter();
    this.armIdle();
  }

  /** A truck drove off and served someone. */
  async serve(next: CrowdState, r: ServeResult) {
    this.state = next;
    this.drawMeter();
    this.armIdle();
    const p = this.people[r.index];
    if (!p) return;
    this.people.splice(r.index, 1);
    p.bubble?.destroy();
    this.setFace(p, "excited");
    this.setArms(p, "up");
    const vipHit = r.match && r.vip;
    this.float(p.root.x, p.root.y - 52 * this.scale, vipHit ? `VIP x3  +${r.tip}` : `+${r.tip}`, r.match ? "#ffb703" : "#ffffff", vipHit ? 20 : 16);
    if (r.match) {
      sfx.tap();
      this.hearts(p.root.x, p.root.y - 40 * this.scale);
      if (vipHit) {
        this.scene.time.delayedCall(120, () => sfx.tap());
        this.confetti(p.root.x, p.root.y - 44 * this.scale);
        this.scene.cameras.main.shake(120, 0.004);
      }
    } else {
      // The customer at the front was skipped.
      const front = this.people[0];
      if (front) this.grumble(front);
      if (front && r.skippedVip) this.float(front.root.x, front.root.y - 70 * this.scale, "Hmph!", "#ff6b6b", 15);
    }
    await this.tween({ targets: p.body, y: -16, duration: 150, yoyo: true, repeat: 1, ease: "Quad.easeOut" });
    this.setArms(p, "wave");
    this.scene.tweens.add({
      targets: p.root,
      x: this.dir === 1 ? GAME_WIDTH + 30 : -30,
      duration: 900,
      ease: "Sine.easeIn",
      onComplete: () => p.root.destroy(),
    });
    // Everyone behind shuffles up, with a little walking bounce.
    this.people.forEach((q, i) => {
      if (i >= r.index) {
        this.scene.tweens.add({ targets: q.root, x: this.slotX(i), alpha: i < this.visible ? 1 : 0, duration: 420, delay: 60 * (i - r.index) });
        this.scene.tweens.add({ targets: q.body, y: -3, duration: 105, yoyo: true, repeat: 1, delay: 60 * (i - r.index) });
      }
    });
    this.refreshFaces();
  }

  /** A blocked tap: the crowd gasps. */
  gasp() {
    this.armIdle();
    for (const p of this.visiblePeople()) this.setFace(p, "oh");
    this.scene.time.delayedCall(650, () => this.refreshFaces());
  }

  celebrate() {
    this.idle?.remove();
    if (this.people.length === 0) {
      // Everyone was served: a few happy customers walk back in to cheer.
      const n = Math.min(this.visible, 5);
      this.people = Array.from({ length: n }, (_, i) => {
        const p = this.makePerson("red");
        p.root.setPosition(this.dir === 1 ? GAME_WIDTH + 30 + i * 20 : -30 - i * 20, this.feetY);
        this.scene.tweens.add({ targets: p.root, x: this.slotX(i), duration: 700, delay: i * 90, ease: "Quad.easeOut" });
        return p;
      });
    }
    this.visiblePeople().forEach((p, i) => {
      this.setFace(p, "excited");
      this.setArms(p, "up");
      this.scene.tweens.add({ targets: p.body, y: -10, duration: 220, yoyo: true, repeat: -1, delay: i * 90 });
    });
  }

  mourn() {
    this.idle?.remove();
    for (const p of this.visiblePeople()) {
      this.setFace(p, "sad");
      this.setArms(p, "down");
    }
  }

  destroy() {
    this.idle?.remove();
    this.root.destroy();
  }

  // ---------- drawing ----------

  private slotX(i: number) {
    return this.x0 + this.dir * i * this.step;
  }

  private visiblePeople() {
    return this.people.slice(0, this.visible);
  }

  private makePerson(color: IngredientColor, vip = false): Person {
    const s = this.scene;
    const k = this.born++;
    const skin = SKIN[(k * 5 + 1) % SKIN.length];
    const hair = HAIR[(k * 3) % HAIR.length];
    const shirt = vip ? GOLD : SHIRT[(k * 4 + 2) % SHIRT.length];
    const g = s.add.graphics();
    if (vip) g.fillStyle(0xffd166, 0.45).fillEllipse(0, 0, 30, 9); // spotlight
    g.fillStyle(0x000000, 0.18).fillEllipse(0, 0, 18, 5);
    g.fillStyle(vip ? 0x15121f : 0x2c3550).fillRoundedRect(-5, -10, 4, 10, 2).fillRoundedRect(1, -10, 4, 10, 2);
    g.fillStyle(0xffffff).fillEllipse(-3, -0.5, 7, 3).fillEllipse(3, -0.5, 7, 3); // soles
    g.fillStyle(0x1b1d24).fillEllipse(-3, -1.5, 6, 3).fillEllipse(3, -1.5, 6, 3);
    // tapered torso: shoulders wider than waist, darker hem
    g.fillStyle(shirt).fillRoundedRect(-8.5, -24, 17, 8, 5).fillRoundedRect(-7.5, -19, 15, 10, 3);
    g.fillStyle(Phaser.Display.Color.IntegerToColor(shirt).darken(15).color).fillRect(-7.5, -11, 15, 2);
    if (vip) {
      g.fillStyle(0x15121f).fillTriangle(-6, -24, -1, -24, -3, -13).fillTriangle(6, -24, 1, -24, 3, -13); // lapels
      g.fillStyle(0xc9441f).fillTriangle(-3, -24, 0, -22.5, -3, -21).fillTriangle(3, -24, 0, -22.5, 3, -21); // bowtie
    }
    const head = s.add.graphics();
    head.fillStyle(skin).fillCircle(0, -32, 8.5);
    head.fillStyle(Phaser.Display.Color.IntegerToColor(skin).darken(8).color).fillCircle(0, -30.2, 1.3); // nose
    head.fillStyle(hair);
    const style = vip ? -1 : k % 4;
    if (style === 0) head.slice(0, -32, 9, Math.PI, 0, false).fillPath(); // short
    if (style === 1) head.slice(0, -32, 9.5, Math.PI * 0.95, Math.PI * 0.05, false).fillPath().fillCircle(0, -42, 3.5); // bun
    if (style === 2) head.slice(0, -32, 9.5, Math.PI * 0.85, Math.PI * 0.15, false).fillPath().fillRect(-9.5, -33, 3.5, 9).fillRect(6, -33, 3.5, 9); // long
    if (style === 3) head.fillStyle(pastel(shirt)).slice(0, -33, 9.5, Math.PI, 0, false).fillPath().fillRect(-1, -35, 13, 3); // cap
    if (vip) head.fillStyle(0x15121f).fillEllipse(1, -39.5, 19, 6).fillCircle(2, -43, 1.6); // beret
    head.fillStyle(0xff8fa3, 0.55).fillCircle(-5, -29, 1.8).fillCircle(5, -29, 1.8);
    const arms = s.add.graphics();
    const face = s.add.graphics();
    const parts: Phaser.GameObjects.GameObject[] = [g, arms, head, face];
    if (vip) {
      const star = s.add.star(7, -43, 5, 2, 4.6, 0xffd166).setStrokeStyle(1, 0xb8860b);
      s.tweens.add({ targets: star, angle: 360, duration: 2400, repeat: -1 });
      parts.push(star);
    }
    const body = s.add.container(0, 0, parts);
    const root = s.add.container(0, this.feetY, [body]).setScale(this.scale);
    this.root.add(root);
    const p: Person = { root, body, face, arms, color, vip, shirt, skin };
    this.setArms(p, "down");
    // idle bob and blink, each person on their own beat
    s.tweens.add({ targets: body, y: -1.5, duration: 520 + (k % 5) * 70, yoyo: true, repeat: -1, ease: "Sine.easeInOut" });
    return p;
  }

  private setArms(p: Person, arms: Arms) {
    const a = p.arms.clear().lineStyle(3.5, p.shirt);
    const hand = (x: number, y: number) => p.arms.fillStyle(p.skin).fillCircle(x, y, 2.2);
    const pairs: Record<Arms, [number, number, number, number]> = {
      down: [-11, -11, 11, -11],
      up: [-12, -36, 12, -36],
      wave: [-11, -11, 13, -34],
      hips: [-12, -16, 12, -16],
    };
    const [lx, ly, rx, ry] = pairs[arms];
    a.lineBetween(-7, -21, lx, ly).lineBetween(7, -21, rx, ry);
    hand(lx, ly);
    hand(rx, ry);
  }

  private setFace(p: Person, face: Face) {
    const f = p.face.clear();
    const ink = 0x15121f;
    if (p.vip) {
      f.fillStyle(ink).fillCircle(-3.3, -32.5, 2.6).fillCircle(3.3, -32.5, 2.6).fillRect(-1, -33.2, 2, 0.9); // shades
      f.fillStyle(0xffffff, 0.7).fillCircle(-4, -33.4, 0.7).fillCircle(2.6, -33.4, 0.7);
    } else if (face === "excited") {
      f.lineStyle(1.4, ink).beginPath().arc(-3, -32, 1.8, Math.PI, 0).strokePath();
      f.beginPath().arc(3, -32, 1.8, Math.PI, 0).strokePath();
    } else {
      f.fillStyle(0xffffff).fillEllipse(-3, -32.5, 3.6, 4).fillEllipse(3, -32.5, 3.6, 4);
      f.fillStyle(ink).fillEllipse(-3, -32.3, 2.4, 2.9).fillEllipse(3, -32.3, 2.4, 2.9);
      f.fillStyle(0xffffff).fillCircle(-2.4, -33.2, 0.7).fillCircle(3.6, -33.2, 0.7);
    }
    f.lineStyle(1.3, 0x7a1f2b);
    if (face === "excited") f.fillStyle(0x7a1f2b).fillEllipse(0, -27, 5, 4);
    if (face === "happy") f.beginPath().arc(0, -29, 2.8, 0.2, Math.PI - 0.2).strokePath();
    if (face === "sad") f.beginPath().arc(0, -25.5, 2.6, Math.PI + 0.3, -0.3).strokePath();
    if (face === "oh") f.fillStyle(0x7a1f2b).fillCircle(0, -27.3, 1.6);
    if (face === "impatient") {
      f.lineBetween(-2.5, -27.5, 2.5, -27.5);
      f.lineStyle(1.2, ink).lineBetween(-5, -36.5, -1.5, -35.3).lineBetween(5, -36.5, 1.5, -35.3);
    }
  }

  /** Baseline faces follow the crowd's mood; the front customer shows their order. */
  private refreshFaces() {
    const mood = this.state.mood;
    const base: Face = mood <= 0 ? "sad" : mood === 1 ? "impatient" : mood >= MAX_MOOD - 1 ? "excited" : "happy";
    this.people.forEach((p, i) => {
      this.setFace(p, i === 0 && base === "excited" ? "happy" : base);
      this.setArms(p, "down");
      if (i < this.visible) this.showOrder(p, i === 0);
      else if (p.bubble) {
        p.bubble.destroy();
        p.bubble = undefined;
      }
    });
  }

  /** Every visible customer shows their order as a real dish picture. The front one is big with a NEXT tag. */
  private showOrder(p: Person, front = true) {
    if (p.bubble && p.bubbleFront === front) return;
    p.bubble?.destroy();
    const s = this.scene;
    const w = front ? 34 : 21;
    const h = front ? 28 : 18;
    const border = front ? 0x1f7a78 : p.vip ? 0xb8860b : 0x2b2d42;
    const g = s.add.graphics();
    g.fillStyle(0x000000, 0.25).fillRoundedRect(-w / 2, -h / 2 + 2, w, h, 8);
    g.fillStyle(p.vip ? 0xfff4c2 : 0xffffff).fillRoundedRect(-w / 2, -h / 2, w, h, 8);
    g.fillTriangle(-3, h / 2 - 1, 3, h / 2 - 1, 0, h / 2 + 5);
    g.lineStyle(front ? 2 : 1.5, border).strokeRoundedRect(-w / 2, -h / 2, w, h, 8);
    g.lineBetween(-3, h / 2, 0, h / 2 + 5).lineBetween(3, h / 2, 0, h / 2 + 5);
    const icon = s.add.image(0, 0, `dish-${p.color}`).setDisplaySize(w - 4, (w - 4) * 0.81);
    const parts: Phaser.GameObjects.GameObject[] = [g, icon];
    if (front) {
      parts.push(
        s.add
          .text(0, -h / 2 - 1, "NEXT", { fontFamily: FONT, fontSize: "8px", fontStyle: "bold", color: "#ffffff", backgroundColor: "#1f7a78", padding: { x: 3, y: 0 } })
          .setOrigin(0.5)
          .setResolution(4),
      );
    }
    if (p.vip) {
      parts.push(
        s.add
          .text(w / 2 - 1, -h / 2 - 1, "x3", { fontFamily: FONT, fontSize: "7px", fontStyle: "bold", color: "#ffffff", backgroundColor: "#b8860b", padding: { x: 2, y: 0 } })
          .setOrigin(0.5)
          .setResolution(4),
      );
    }
    const y = this.bubbleBeside && front ? -30 : -45 - h / 2 - 5;
    p.bubble = s.add.container(this.bubbleBeside && front ? -24 : front ? -5 : 0, y, parts).setScale(0);
    p.bubbleFront = front;
    p.root.add(p.bubble);
    s.tweens.add({ targets: p.bubble, scale: 1, duration: 260, ease: "Back.easeOut" });
    s.tweens.add({ targets: p.bubble, y: y - 1.5, duration: 900, yoyo: true, repeat: -1, ease: "Sine.easeInOut", delay: 260 });
  }

  private grumble(p: Person) {
    this.setFace(p, "impatient");
    this.setArms(p, "hips");
    if (p.bubble) this.scene.tweens.add({ targets: p.bubble, angle: 10, duration: 70, yoyo: true, repeat: 3 });
  }

  /** No tap for a while: the front customer gets restless. */
  private armIdle() {
    this.idle?.remove();
    this.idle = this.scene.time.addEvent({
      delay: 7000,
      loop: true,
      callback: () => {
        const p = this.people[0];
        if (!p) return;
        this.grumble(p);
        this.scene.tweens.add({ targets: p.body, x: 1.5, duration: 90, yoyo: true, repeat: 5 });
        this.scene.time.delayedCall(1600, () => this.refreshFaces());
      },
    });
  }

  private drawMeter() {
    const g = this.pips.clear();
    for (let i = 0; i < MAX_MOOD; i++) {
      const on = i < this.state.mood;
      g.fillStyle(on ? 0xff6b8a : 0xd9d4c7).fillCircle(-4.4 - (MAX_MOOD - 1 - i) * 11, 0, 4.4);
    }
    this.tipsText.setText(`Tips ${this.state.tips}`);
  }

  private float(x: number, y: number, text: string, color: string, size = 16) {
    const t = this.scene.add
      .text(x, y, text, { fontFamily: FONT, fontSize: `${size}px`, fontStyle: "bold", color, stroke: "#2b2d42", strokeThickness: 4 })
      .setOrigin(0.5)
      .setResolution(3)
      .setDepth(6);
    t.x = Phaser.Math.Clamp(x, t.width / 2 + 6, GAME_WIDTH - t.width / 2 - 6);
    this.scene.tweens.add({ targets: t, y: y - 26, alpha: 0, duration: 900, ease: "Quad.easeOut", onComplete: () => t.destroy() });
  }

  private confetti(x: number, y: number) {
    const cols = [0xffd166, 0xef476f, 0x3a86ff, 0x06d6a0, 0xffffff];
    for (let i = 0; i < 18; i++) {
      const c = this.scene.add.rectangle(x, y, 4, 7, cols[i % cols.length]).setDepth(6).setAngle(Phaser.Math.Between(0, 180));
      const a = (i / 18) * Math.PI * 2;
      this.scene.tweens.add({
        targets: c,
        x: x + Math.cos(a) * Phaser.Math.Between(24, 46),
        y: y + Math.sin(a) * Phaser.Math.Between(16, 34) + 20,
        angle: c.angle + 300,
        alpha: 0,
        duration: 900,
        ease: "Quad.easeOut",
        onComplete: () => c.destroy(),
      });
    }
  }

  private hearts(x: number, y: number) {
    for (let i = 0; i < 4; i++) {
      const h = this.scene.add.graphics().setDepth(6);
      h.fillStyle(0xff6b8a).fillCircle(-2, 0, 2.6).fillCircle(2, 0, 2.6).fillTriangle(-4.4, 1, 4.4, 1, 0, 6);
      h.setPosition(x, y);
      this.scene.tweens.add({
        targets: h,
        x: x + Phaser.Math.Between(-18, 18),
        y: y - Phaser.Math.Between(18, 34),
        alpha: 0,
        duration: 800,
        delay: i * 60,
        onComplete: () => h.destroy(),
      });
    }
  }

  private tween(cfg: Phaser.Types.Tweens.TweenBuilderConfig) {
    return new Promise<void>((resolve) => this.scene.tweens.add({ ...cfg, onComplete: () => resolve() }));
  }
}
