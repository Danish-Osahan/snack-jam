import Phaser from "phaser";
import { GAME_HEIGHT, GAME_WIDTH } from "../config";
import { UI } from "../colors";
import type { GamePhase } from "../game/types";

export class ResultScene extends Phaser.Scene {
  constructor() {
    super("result");
  }
  create(data: { phase: GamePhase; levelId: number }) {
    const title = data.phase === "won" ? "Cleared!" : "Jam Locked";
    this.add
      .text(GAME_WIDTH / 2, GAME_HEIGHT * 0.4, title, {
        fontFamily: "Arial",
        fontSize: "36px",
        color: UI.text,
      })
      .setOrigin(0.5);

    const again = this.add
      .text(GAME_WIDTH / 2, GAME_HEIGHT * 0.55, "Retry", {
        fontFamily: "Arial",
        fontSize: "24px",
        color: UI.text,
        backgroundColor: "#ff6b35",
        padding: { x: 20, y: 10 },
      })
      .setOrigin(0.5)
      .setInteractive({ useHandCursor: true });
    again.on("pointerup", () => this.scene.start("game", { levelId: data.levelId }));

    const menu = this.add
      .text(GAME_WIDTH / 2, GAME_HEIGHT * 0.65, "Levels", {
        fontFamily: "Arial",
        fontSize: "20px",
        color: "#a0aec0",
      })
      .setOrigin(0.5)
      .setInteractive({ useHandCursor: true });
    menu.on("pointerup", () => this.scene.start("levelSelect"));
  }
}
