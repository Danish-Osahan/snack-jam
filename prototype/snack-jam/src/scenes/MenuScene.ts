import Phaser from "phaser";
import { GAME_HEIGHT, GAME_WIDTH } from "../config";
import { UI } from "../colors";

export class MenuScene extends Phaser.Scene {
  constructor() {
    super("menu");
  }
  create() {
    this.add
      .text(GAME_WIDTH / 2, GAME_HEIGHT * 0.35, "Snack Jam", {
        fontFamily: "Arial",
        fontSize: "42px",
        color: UI.text,
      })
      .setOrigin(0.5);
    this.add
      .text(GAME_WIDTH / 2, GAME_HEIGHT * 0.45, "Food trucks × sandfall scoop", {
        fontFamily: "Arial",
        fontSize: "16px",
        color: "#a0aec0",
      })
      .setOrigin(0.5);

    const play = this.add
      .text(GAME_WIDTH / 2, GAME_HEIGHT * 0.6, "Play", {
        fontFamily: "Arial",
        fontSize: "28px",
        color: UI.text,
        backgroundColor: "#ff6b35",
        padding: { x: 24, y: 12 },
      })
      .setOrigin(0.5)
      .setInteractive({ useHandCursor: true });

    play.on("pointerup", () => this.scene.start("levelSelect"));
  }
}
