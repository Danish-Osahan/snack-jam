import Phaser from "phaser";
import { GAME_WIDTH } from "../config";
import { UI } from "../colors";
import { LEVELS } from "../levels";

export class LevelSelectScene extends Phaser.Scene {
  constructor() {
    super("levelSelect");
  }

  create() {
    this.add
      .text(GAME_WIDTH / 2, 48, "Levels", {
        fontFamily: "Arial",
        fontSize: "28px",
        color: UI.text,
      })
      .setOrigin(0.5);

    const cols = 2;
    const startY = 100;
    const rowH = 44;
    const colW = GAME_WIDTH / cols;

    LEVELS.forEach((level, i) => {
      const col = i % cols;
      const row = Math.floor(i / cols);
      const x = colW * col + colW / 2;
      const y = startY + row * rowH;
      const btn = this.add
        .text(x, y, `Level ${level.id}`, {
          fontFamily: "Arial",
          fontSize: "18px",
          color: UI.text,
          backgroundColor: "#2d3748",
          padding: { x: 14, y: 8 },
        })
        .setOrigin(0.5)
        .setInteractive({ useHandCursor: true });
      btn.on("pointerup", () => this.scene.start("game", { levelId: level.id }));
    });
  }
}
