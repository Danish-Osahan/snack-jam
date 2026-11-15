import Phaser from "phaser";
import { getLevelById } from "../levels";
import { GameController } from "../game/gameController";
import { ParkingView } from "../ui/ParkingView";
import { SandView } from "../ui/SandView";
import { HudView } from "../ui/HudView";

export class GameScene extends Phaser.Scene {
  private controller!: GameController;
  private levelId = 1;
  private layer?: Phaser.GameObjects.Container;

  constructor() {
    super("game");
  }

  init(data: { levelId: number }) {
    this.levelId = data.levelId;
    this.controller = GameController.fromLevel(getLevelById(data.levelId));
  }

  create() {
    this.renderAll();
  }

  private renderAll() {
    this.layer?.destroy(true);
    this.layer = this.add.container(0, 0);
    const snap = this.controller.getSnapshot();

    const hud = new HudView(this).build(snap, {
      onExtraBay: () => {
        this.controller.useExtraBay();
        this.afterAction();
      },
      onRetry: () => this.scene.restart({ levelId: this.levelId }),
    });
    this.layer.add(hud);

    const parking = new ParkingView(this, 40, 160).build(snap, (id) => {
      this.controller.tapTruck(id);
      this.afterAction();
    });
    this.layer.add(parking);

    const sand = new SandView(this, 40, 420).build(snap);
    this.layer.add(sand);
  }

  private afterAction() {
    const snap = this.controller.getSnapshot();
    if (snap.phase === "won" || snap.phase === "lost") {
      this.scene.start("result", { phase: snap.phase, levelId: this.levelId });
      return;
    }
    this.renderAll();
  }
}
