import Phaser from "phaser";
import { GAME_WIDTH } from "../config";
import { UI } from "../colors";
import type { PublicSnapshot } from "../game/gameController";

export class HudView {
  constructor(private scene: Phaser.Scene) {}

  build(
    snap: PublicSnapshot,
    handlers: { onExtraBay: () => void; onRetry: () => void },
  ): Phaser.GameObjects.Container {
    const root = this.scene.add.container(0, 0);
    if (snap.tutorial) {
      root.add(
        this.scene.add
          .text(GAME_WIDTH / 2, 24, snap.tutorial, {
            fontFamily: "Arial",
            fontSize: "14px",
            color: UI.text,
            wordWrap: { width: GAME_WIDTH - 32 },
            align: "center",
          })
          .setOrigin(0.5, 0),
      );
    }
    root.add(
      this.scene.add.text(16, 72, `Bays ${snap.bayOccupied}/${snap.bayCapacity}`, {
        fontSize: "14px",
        color: UI.text,
      }),
    );
    if (snap.extraBayAvailable) {
      const btn = this.scene.add
        .text(GAME_WIDTH - 16, 72, "+Bay", {
          fontSize: "16px",
          color: UI.text,
          backgroundColor: "#2a9d8f",
          padding: { x: 10, y: 6 },
        })
        .setOrigin(1, 0)
        .setInteractive({ useHandCursor: true });
      btn.on("pointerup", handlers.onExtraBay);
      root.add(btn);
    }
    const retry = this.scene.add
      .text(GAME_WIDTH - 16, 110, "Retry", {
        fontSize: "14px",
        color: "#a0aec0",
      })
      .setOrigin(1, 0)
      .setInteractive({ useHandCursor: true });
    retry.on("pointerup", handlers.onRetry);
    root.add(retry);
    return root;
  }
}
