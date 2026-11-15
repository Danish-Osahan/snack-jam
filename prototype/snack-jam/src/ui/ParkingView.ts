import Phaser from "phaser";
import { CELL } from "../config";
import { INGREDIENT_HEX, UI } from "../colors";
import type { PublicSnapshot } from "../game/gameController";

export class ParkingView {
  constructor(
    private scene: Phaser.Scene,
    private originX: number,
    private originY: number,
  ) {}

  build(snap: PublicSnapshot, onTapTruck: (id: string) => void): Phaser.GameObjects.Container {
    const root = this.scene.add.container(this.originX, this.originY);
    for (let y = 0; y < snap.gridHeight; y++) {
      for (let x = 0; x < snap.gridWidth; x++) {
        const rect = this.scene.add
          .rectangle(x * CELL + CELL / 2, y * CELL + CELL / 2, CELL - 2, CELL - 2, 0x2d3748)
          .setStrokeStyle(1, 0x4a5568);
        root.add(rect);
      }
    }
    for (const b of snap.blockers) {
      root.add(
        this.scene.add.rectangle(
          b.x * CELL + CELL / 2,
          b.y * CELL + CELL / 2,
          CELL - 8,
          CELL - 8,
          0x1a202c,
        ),
      );
    }
    for (const t of snap.trucks) {
      if (t.departed || t.bayIndex !== null) continue;
      const color = Phaser.Display.Color.HexStringToColor(INGREDIENT_HEX[t.color]).color;
      const body = this.scene.add
        .rectangle(t.x * CELL + CELL / 2, t.y * CELL + CELL / 2, CELL - 10, CELL - 10, color)
        .setInteractive({ useHandCursor: true });
      body.on("pointerup", () => onTapTruck(t.id));
      const arrow = this.scene.add
        .text(t.x * CELL + CELL / 2, t.y * CELL + CELL / 2, t.facing, {
          fontSize: "14px",
          color: UI.truckBody,
        })
        .setOrigin(0.5);
      root.add(body);
      root.add(arrow);
    }
    return root;
  }
}
