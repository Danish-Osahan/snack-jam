import Phaser from "phaser";
import { GAME_HEIGHT, GAME_WIDTH, RES } from "../config";
import { UI } from "../colors";
import { sfx } from "./sfx";

export const FONT =
  'ui-rounded, "SF Pro Rounded", "Arial Rounded MT Bold", "Trebuchet MS", system-ui, sans-serif';

/** Call first in every scene's create(): maps logical units onto the hi-res canvas. */
export function setupScene(scene: Phaser.Scene, asphaltFromY = GAME_HEIGHT): void {
  scene.cameras.main.setOrigin(0, 0).setZoom(RES);
  const g = scene.add.graphics();
  g.fillStyle(UI.wall).fillRect(0, 0, GAME_WIDTH, GAME_HEIGHT);
  if (asphaltFromY < GAME_HEIGHT) {
    g.fillStyle(UI.asphalt).fillRect(0, asphaltFromY, GAME_WIDTH, GAME_HEIGHT - asphaltFromY);
    g.fillStyle(0x000000, 0.12).fillRect(0, asphaltFromY, GAME_WIDTH, 5);
  }
}

export function label(
  scene: Phaser.Scene,
  x: number,
  y: number,
  text: string,
  size: number,
  color: string = UI.ink,
  extra: Phaser.Types.GameObjects.Text.TextStyle = {},
): Phaser.GameObjects.Text {
  return scene.add
    .text(x, y, text, {
      fontFamily: FONT,
      fontSize: `${size}px`,
      fontStyle: "bold",
      color,
      ...extra,
    })
    .setOrigin(0.5)
    .setResolution(RES);
}

export function button(
  scene: Phaser.Scene,
  x: number,
  y: number,
  w: number,
  h: number,
  text: string,
  fill: number,
  onTap: () => void,
  size = 18,
): Phaser.GameObjects.Container {
  const r = Math.min(14, h / 2);
  const g = scene.add.graphics();
  g.fillStyle(0x000000, 0.2).fillRoundedRect(-w / 2, -h / 2 + 4, w, h, r);
  g.fillStyle(fill).fillRoundedRect(-w / 2, -h / 2, w, h, r);
  g.fillStyle(0xffffff, 0.18).fillRoundedRect(-w / 2 + 3, -h / 2 + 3, w - 6, h / 2 - 3, r - 3);
  const c = scene.add.container(x, y, [g, label(scene, 0, 0, text, size, UI.white)]);
  c.setSize(w, h).setInteractive({ useHandCursor: true });
  c.on("pointerdown", () => c.setScale(0.94));
  c.on("pointerout", () => c.setScale(1));
  c.on("pointerup", () => {
    c.setScale(1);
    sfx.tap();
    onTap();
  });
  return c;
}
