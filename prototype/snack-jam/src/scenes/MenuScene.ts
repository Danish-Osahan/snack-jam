import Phaser from "phaser";
import { GAME_HEIGHT, GAME_WIDTH } from "../config";
import { UI } from "../colors";
import { makeTruck } from "../ui/BoardView";
import { button, label, setupScene } from "../ui/kit";

export class MenuScene extends Phaser.Scene {
  constructor() {
    super("menu");
  }
  create() {
    setupScene(this, GAME_HEIGHT * 0.52);
    label(this, GAME_WIDTH / 2, 230, "Snack Jam", 54);
    label(this, GAME_WIDTH / 2, 284, "Park the trucks. Fill the orders.", 16, UI.inkSoft);

    (["red", "yellow", "green", "blue"] as const).forEach((color, i) => {
      const truck = makeTruck(this, 90 + i * 70, 520, color, i + 1, 4).setScale(1.25);
      this.tweens.add({
        targets: truck,
        y: 512,
        duration: 700,
        delay: i * 140,
        yoyo: true,
        repeat: -1,
        ease: "Sine.easeInOut",
      });
    });

    button(this, GAME_WIDTH / 2, 660, 200, 64, "Play", UI.accent, () => this.scene.start("levelSelect"), 28);
  }
}
