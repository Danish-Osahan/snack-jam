import Phaser from "phaser";
import { CELL } from "../config";
import { INGREDIENT_HEX } from "../colors";
import type { PublicSnapshot } from "../game/gameController";

export class SandView {
  constructor(
    private scene: Phaser.Scene,
    private originX: number,
    private originY: number,
  ) {}

  build(snap: PublicSnapshot): Phaser.GameObjects.Container {
    const root = this.scene.add.container(this.originX, this.originY);
    const maxH = Math.max(4, ...snap.sand.map((c) => c.length));
    snap.sand.forEach((col, x) => {
      col.forEach((color, y) => {
        // y=0 ground at bottom of view
        const px = x * CELL + CELL / 2;
        const py = (maxH - 1 - y) * (CELL * 0.55) + CELL * 0.3;
        const hex = Phaser.Display.Color.HexStringToColor(INGREDIENT_HEX[color]).color;
        root.add(this.scene.add.rectangle(px, py, CELL - 12, CELL * 0.5, hex));
      });
      root.add(
        this.scene.add
          .text(x * CELL + CELL / 2, maxH * (CELL * 0.55) + 8, `Bay ${x}`, {
            fontSize: "12px",
            color: "#a0aec0",
          })
          .setOrigin(0.5, 0),
      );
    });
    for (const t of snap.trucks) {
      if (t.bayIndex === null || t.departed) continue;
      const hex = Phaser.Display.Color.HexStringToColor(INGREDIENT_HEX[t.color]).color;
      const px = t.bayIndex * CELL + CELL / 2;
      const py = maxH * (CELL * 0.55) + 40;
      root.add(this.scene.add.rectangle(px, py, CELL - 10, CELL - 14, hex));
      root.add(
        this.scene.add
          .text(px, py, `${t.filled}/${t.capacity}`, { fontSize: "12px", color: "#fff" })
          .setOrigin(0.5),
      );
    }
    return root;
  }
}
