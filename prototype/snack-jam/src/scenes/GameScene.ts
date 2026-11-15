import Phaser from "phaser";
import { GAME_WIDTH } from "../config";
import { UI } from "../colors";
import { getLevelById } from "../levels";
import { GameController } from "../game/gameController";

export class GameScene extends Phaser.Scene {
  private controller!: GameController;
  private statusText!: Phaser.GameObjects.Text;
  private levelId = 1;

  constructor() {
    super("game");
  }

  init(data: { levelId: number }) {
    this.levelId = data.levelId;
    this.controller = GameController.fromLevel(getLevelById(data.levelId));
  }

  create() {
    this.statusText = this.add
      .text(GAME_WIDTH / 2, 40, "", {
        fontFamily: "Arial",
        fontSize: "16px",
        color: UI.text,
        align: "center",
      })
      .setOrigin(0.5);
    this.redraw();
  }

  private redraw() {
    const snap = this.controller.getSnapshot();
    this.statusText.setText(
      `Level playing — trucks ${snap.trucks.filter((t) => !t.departed).length} left\n(full UI in next task)`,
    );
    if (snap.phase === "won" || snap.phase === "lost") {
      this.scene.start("result", { phase: snap.phase, levelId: this.levelId });
    }
  }
}
