import Phaser from "phaser";
import { GAME_HEIGHT, GAME_WIDTH } from "./config";

class PlaceholderScene extends Phaser.Scene {
  constructor() {
    super("placeholder");
  }
  create() {
    this.add
      .text(GAME_WIDTH / 2, GAME_HEIGHT / 2, "Snack Jam", {
        fontFamily: "Arial",
        fontSize: "32px",
        color: "#ffffff",
      })
      .setOrigin(0.5);
  }
}

new Phaser.Game({
  type: Phaser.AUTO,
  parent: "game",
  width: GAME_WIDTH,
  height: GAME_HEIGHT,
  backgroundColor: "#1a1a2e",
  scale: {
    mode: Phaser.Scale.FIT,
    autoCenter: Phaser.Scale.CENTER_BOTH,
  },
  scene: [PlaceholderScene],
});
