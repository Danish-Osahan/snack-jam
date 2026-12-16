import Phaser from "phaser";
import { GAME_HEIGHT, GAME_WIDTH } from "../config";
import { INGREDIENT, UI } from "../colors";
import { LEVELS, getLevelById } from "../levels";
import { GameController } from "../game/gameController";
import { solve } from "../game/solver";
import { BoardView } from "../ui/BoardView";
import { button, label, setupScene } from "../ui/kit";
import { sfx } from "../ui/sfx";

const REASON: Record<string, string> = {
  path_blocked: "Path is blocked",
  bays_full: "All bays are full",
};

export class GameScene extends Phaser.Scene {
  private controller!: GameController;
  private levelId = 1;
  private layer?: Phaser.GameObjects.Container;
  private board?: BoardView;
  private busy = false;

  constructor() {
    super("game");
  }

  init(data: { levelId: number }) {
    this.levelId = data.levelId;
    this.controller = GameController.fromLevel(getLevelById(data.levelId));
    this.busy = false;
    this.layer = undefined;
    this.board = undefined;
  }

  create() {
    setupScene(this, 326);
    this.draw();
  }

  private draw() {
    this.layer?.destroy(true);
    const layer = (this.layer = this.add.container(0, 0));
    const snap = this.controller.getSnapshot();

    layer.add(button(this, 36, 40, 44, 40, "‹", UI.neutral, () => this.scene.start("levelSelect"), 26));
    layer.add(label(this, GAME_WIDTH / 2, 40, `Level ${this.levelId}`, 24));
    if (snap.band === "hard") {
      layer.add(label(this, GAME_WIDTH - 44, 40, "HARD", 13, UI.white, { backgroundColor: "#d7263d", padding: { x: 8, y: 4 } }));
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
        if (!this.busy && this.controller.useExtraBay()) this.draw();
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
      this.toast(REASON[res.reason ?? ""] ?? "Can't move");
      return;
    }
    this.busy = true;
    await this.board?.play(res.events);
    this.busy = false;
    this.draw();
  }

  private undo() {
    if (!this.busy && this.controller.undo()) this.draw();
  }

  /** Show the next tap of a booster-free solution, or say that this position has none. */
  private hint() {
    if (this.busy) return;
    const taps = solve(this.controller, 60_000);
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
      label(this, 0, -34, won ? "Every order filled." : "No truck can park.", 15, UI.inkSoft),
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
