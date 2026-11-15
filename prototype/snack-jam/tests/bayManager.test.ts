import { describe, expect, it } from "vitest";
import { BayManager } from "../src/game/bayManager";

describe("BayManager", () => {
  it("assigns truck to first free bay", () => {
    const bays = new BayManager(2);
    expect(bays.tryAssign("t1")).toBe(0);
    expect(bays.tryAssign("t2")).toBe(1);
    expect(bays.tryAssign("t3")).toBe(null);
  });

  it("honors preferIndex when that slot is free", () => {
    const bays = new BayManager(3);
    expect(bays.tryAssign("t1", 2)).toBe(2);
    expect(bays.tryAssign("t2", 2)).toBe(0); // preferred occupied → lowest free
    expect(bays.isSlotFree(1)).toBe(true);
  });

  it("frees bay on release", () => {
    const bays = new BayManager(1);
    expect(bays.tryAssign("t1")).toBe(0);
    bays.release(0);
    expect(bays.tryAssign("t2")).toBe(0);
  });

  it("addBay increases capacity (Extra Bay booster)", () => {
    const bays = new BayManager(1);
    bays.tryAssign("t1");
    expect(bays.tryAssign("t2")).toBe(null);
    bays.addBay();
    expect(bays.tryAssign("t2")).toBe(1);
  });

  it("occupiedCount and capacity expose state", () => {
    const bays = new BayManager(3);
    bays.tryAssign("a");
    expect(bays.capacity).toBe(3);
    expect(bays.occupiedCount()).toBe(1);
    expect(bays.isFull()).toBe(false);
  });
});
