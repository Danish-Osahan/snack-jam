import Phaser from "phaser";
import { GAME_WIDTH } from "../config";
import { UI } from "../colors";
import { LEVELS } from "../levels";
import { button, label, setupScene } from "../ui/kit";

export class LevelSelectScene extends Phaser.Scene {
  constructor() {
    super("levelSelect");
  }

  create() {
    setupScene(this);
    label(this, GAME_WIDTH / 2, 84, "Levels", 34);

    const cols = 5;
    const tile = 58;
    const gap = 12;
    const startX = (GAME_WIDTH - (cols * tile + (cols - 1) * gap)) / 2 + tile / 2;
    LEVELS.forEach((level, i) => {
      const x = startX + (i % cols) * (tile + gap);
      const y = 170 + Math.floor(i / cols) * (tile + gap);
      const fill = level.band === "hard" ? 0xd7263d : UI.accent;
      button(this, x, y, tile, tile, String(level.id), fill, () => this.scene.start("game", { levelId: level.id }), 22);
    });
    label(this, GAME_WIDTH / 2, 170 + 6 * (tile + gap) + 4, "Red levels are hard.", 14, UI.inkSoft);
  }
}
