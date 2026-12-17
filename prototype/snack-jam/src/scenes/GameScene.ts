import Phaser from "phaser";
import { GAME_HEIGHT, GAME_WIDTH } from "../config";
import { INGREDIENT, UI } from "../colors";
import { LEVELS, getLevelById } from "../levels";
import { GameController } from "../game/gameController";
import { hintLine } from "../game/solver";
import { BoardView } from "../ui/BoardView";
import { CrowdView } from "../ui/CrowdView";
import { replayCrowd, serve, startCrowd, type CrowdState } from "../game/crowd";

/** Lifetime tips, kept on this device. ponytail: localStorage until the real save system exists. */
function addTips(n: number): number {
  const total = Number(localStorage.getItem("snackjam.tips") ?? 0) + n;
  localStorage.setItem("snackjam.tips", String(total));
  return total;
}
import type { IngredientColor } from "../game/types";
import { button, label, setupScene } from "../ui/kit";
import { sfx } from "../ui/sfx";

const REASON: Record<string, string> = {
  path_blocked: "Path is blocked",
  snowed_in: "Snowed in! More trucks must leave first",
  flooded: "The tide is in",
  gate_closed: "The barrier is down",
  bays_full: "All bays are full",
};

export class GameScene extends Phaser.Scene {
  private controller!: GameController;
  private levelId = 1;
  private layer?: Phaser.GameObjects.Container;
  private board?: BoardView;
  private busy = false;
  private crowd?: CrowdView;
  private tipsTotal = 0;
  private crowdStart!: CrowdState;
  private crowdState!: CrowdState;
  /** Colours of the trucks each accepted action sent off, so undo can rewind the crowd. */
  private departures: IngredientColor[][] = [];

  constructor() {
    super("game");
  }

  init(data: { levelId: number }) {
    this.levelId = data.levelId;
    this.controller = GameController.fromLevel(getLevelById(data.levelId));
    this.busy = false;
    this.layer = undefined;
    this.board = undefined;
    this.crowd = undefined;
    const level = getLevelById(data.levelId);
    this.crowdStart = this.crowdState = startCrowd(level.trucks.map((t) => t.color), data.levelId);
    this.departures = [];
  }

  create() {
    setupScene(this, 326);
    this.makeCrowd();
    this.draw();
  }

  /** Crowd sits beside the serving trays; rebuilt when the tray row changes width. */
  private makeCrowd() {
    this.crowd?.destroy();
    const snap = this.controller.getSnapshot();
    const slots = snap.bayCapacity + (snap.extraBayAvailable ? 1 : 0);
    const step = Math.min(66, (GAME_WIDTH - 20) / slots);
    const half = ((slots - 1) / 2) * step + 28;
    // Lot geometry mirrors BoardView: GRID_TOP 446, cell capped by 344x296.
    const cell = Math.min(56, 344 / snap.gridWidth, 296 / snap.gridHeight);
    this.crowd = new CrowdView(this, this.crowdState, {
      plazaTop: 446 + snap.gridHeight * cell + 2,
      plazaBottom: 770,
      bays: { left: GAME_WIDTH / 2 - half, right: GAME_WIDTH / 2 + half },
    });
  }

  private draw() {
    this.layer?.destroy(true);
    const layer = (this.layer = this.add.container(0, 0));
    const snap = this.controller.getSnapshot();

    layer.add(button(this, 36, 40, 44, 40, "‹", UI.neutral, () => this.scene.start("levelSelect"), 26));
    layer.add(label(this, GAME_WIDTH / 2, 40, `Level ${this.levelId}`, 24));
    if (snap.band === "hard") {
      layer.add(label(this, 98, 40, "HARD", 13, UI.white, { backgroundColor: "#d7263d", padding: { x: 8, y: 4 } }));
    }
    if (snap.tutorial) {
      layer.add(
        label(this, GAME_WIDTH / 2, 98, snap.tutorial, 15, UI.inkSoft, {
          wordWrap: { width: GAME_WIDTH - 48 },
          align: "center",
        }),
      );
    }

    this.board = new BoardView(this, snap, {
      onTapTruck: (id) => void this.tapTruck(id),
      onExtraBay: () => {
        if (!this.busy && this.controller.useExtraBay()) {
          this.departures.push([]);
          this.makeCrowd();
          this.draw();
        }
      },
    }, this.board?.sims);
    layer.add(this.board.root);

    const undo = button(this, GAME_WIDTH / 2 - 120, 796, 108, 48, "Undo", UI.neutral, () => this.undo());
    undo.setAlpha(snap.canUndo ? 1 : 0.4);
    layer.add(undo);
    layer.add(button(this, GAME_WIDTH / 2, 796, 108, 48, "Hint", UI.accent, () => this.hint()));
    layer.add(
      button(this, GAME_WIDTH / 2 + 120, 796, 108, 48, "Retry", UI.neutral, () =>
        this.scene.restart({ levelId: this.levelId }),
      ),
    );

    if (snap.phase !== "playing") layer.add(this.resultCard(snap.phase === "won"));
  }

  private async tapTruck(id: string) {
    if (this.busy) return;
    const res = this.controller.tapTruck(id);
    if (!res.ok) {
      this.board?.reject(id);
      this.crowd?.gasp();
      this.toast(REASON[res.reason ?? ""] ?? "Can't move");
      return;
    }
    const color = (truckId: string) => this.controller.getSnapshot().trucks.find((t) => t.id === truckId)!.color;
    const gone = res.events.filter((e) => e.type === "depart").map((e) => color(e.truckId));
    this.departures.push(gone);
    this.busy = true;
    await this.board?.play(res.events);
    this.busy = false;
    gone.forEach((c, i) => {
      const { state, result } = serve(this.crowdState, c);
      this.crowdState = state;
      this.time.delayedCall(i * 260, () => void this.crowd?.serve(state, result));
    });
    const phase = this.controller.getSnapshot().phase;
    if (phase === "won") this.tipsTotal = addTips(this.crowdState.tips);
    this.draw();
    if (phase === "won") this.time.delayedCall(gone.length * 260 + 500, () => this.crowd?.celebrate());
    if (phase === "lost") this.crowd?.mourn();
  }

  private undo() {
    if (this.busy || !this.controller.undo()) return;
    this.departures.pop();
    this.crowdState = replayCrowd(this.crowdStart, this.departures.flat());
    this.crowd?.reset(this.crowdState);
    this.draw();
  }

  /** Show the next tap of a booster-free solution, or say that this position has none. */
  private hint() {
    if (this.busy) return;
    const taps = hintLine(this.controller, this.crowdState);
    if (taps && taps.length > 0) this.board?.hint(taps[0]);
    else this.toast("No way out from here. Undo a move.");
  }

  private toast(message: string) {
    const t = label(this, GAME_WIDTH / 2, 418, message, 15, UI.white, {
      backgroundColor: "#20232b",
      padding: { x: 12, y: 6 },
    });
    this.tweens.add({ targets: t, alpha: 0, y: 404, delay: 600, duration: 300, onComplete: () => t.destroy() });
  }

  private resultCard(won: boolean): Phaser.GameObjects.Container {
    if (won) sfx.win();
    else sfx.lose();
    const cx = GAME_WIDTH / 2;
    const dim = this.add
      .rectangle(cx, GAME_HEIGHT / 2, GAME_WIDTH, GAME_HEIGHT, 0x14161d, 0.62)
      .setInteractive(); // swallow taps on the board underneath
    const g = this.add.graphics();
    g.fillStyle(0xffffff).fillRoundedRect(-150, -120, 300, 240, 22);
    const next = LEVELS.find((l) => l.id === this.levelId + 1);
    const card = this.add.container(cx, 400, [
      g,
      label(this, 0, -72, won ? "Cleared!" : "Jam locked", 34),
      label(this, 0, -34, won ? `Tips +${this.crowdState.tips}  ·  Total ${this.tipsTotal}` : "No truck can park.", 15, UI.inkSoft),
      won
        ? next
          ? button(this, 0, 24, 220, 54, "Next level", UI.accent, () =>
              this.scene.restart({ levelId: next.id }),
            )
          : button(this, 0, 24, 220, 54, "All levels done", UI.accent, () => this.scene.start("levelSelect"))
        : button(this, 0, 24, 220, 54, "Undo last move", UI.accent, () => this.undo()),
      won
        ? button(this, 0, 86, 220, 44, "Levels", UI.neutral, () => this.scene.start("levelSelect"), 16)
        : button(this, 0, 86, 220, 44, "Retry", UI.neutral, () => this.scene.restart({ levelId: this.levelId }), 16),
    ]);
    card.setScale(0.7);
    this.tweens.add({ targets: card, scale: 1, duration: 260, ease: "Back.easeOut" });

    const out = this.add.container(0, 0, [dim, card]);
    if (won) {
      const colors = Object.values(INGREDIENT);
      for (let i = 0; i < 28; i++) {
        const bit = this.add.rectangle(Phaser.Math.Between(10, GAME_WIDTH - 10), -20, 8, 12, colors[i % colors.length]);
        out.add(bit);
        this.tweens.add({
          targets: bit,
          y: GAME_HEIGHT + 20,
          angle: Phaser.Math.Between(-360, 360),
          duration: Phaser.Math.Between(1100, 2000),
          delay: Phaser.Math.Between(0, 500),
        });
      }
    }
    return out;
  }
}
