import type { BayManager } from "./bayManager";

export class ExtraBayBooster {
  private used = false;

  clone(): ExtraBayBooster {
    const b = new ExtraBayBooster();
    b.used = this.used;
    return b;
  }

  canUse(): boolean {
    return !this.used;
  }

  use(bays: BayManager): boolean {
    if (this.used) return false;
    bays.addBay();
    this.used = true;
    return true;
  }
}
