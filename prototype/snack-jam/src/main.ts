import Phaser from "phaser";
import { GAME_HEIGHT, GAME_WIDTH, RES } from "./config";
import { BootScene } from "./scenes/BootScene";
import { MenuScene } from "./scenes/MenuScene";
import { LevelSelectScene } from "./scenes/LevelSelectScene";
import { GameScene } from "./scenes/GameScene";

const game = new Phaser.Game({
  type: Phaser.AUTO,
  parent: "game",
  width: GAME_WIDTH * RES,
  height: GAME_HEIGHT * RES,
  backgroundColor: "#fff1d6",
  scale: {
    mode: Phaser.Scale.FIT,
    autoCenter: Phaser.Scale.CENTER_BOTH,
  },
  scene: [BootScene, MenuScene, LevelSelectScene, GameScene],
});

// Dev-only handle for debugging from the browser console.
if (import.meta.env.DEV) (window as unknown as { game: Phaser.Game }).game = game;
