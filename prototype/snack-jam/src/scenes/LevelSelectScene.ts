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

    LEVELS.forEach((level, i) => {
      const y = 120 + i * 56;
      const btn = this.add
        .text(GAME_WIDTH / 2, y, `Level ${level.id}`, {
          fontFamily: "Arial",
          fontSize: "22px",
          color: UI.text,
          backgroundColor: "#2d3748",
          padding: { x: 20, y: 10 },
        })
        .setOrigin(0.5)
        .setInteractive({ useHandCursor: true });
      btn.on("pointerup", () => this.scene.start("game", { levelId: level.id }));
    });
  }
}
