import Phaser from "phaser";

export class BootScene extends Phaser.Scene {
  constructor() {
    super("boot");
  }
  preload() {
    for (const c of ["red", "green", "blue", "yellow", "purple"]) this.load.image(`dish-${c}`, `dishes/${c}.png`);
  }
  create() {
    this.scene.start("menu");
  }
}
