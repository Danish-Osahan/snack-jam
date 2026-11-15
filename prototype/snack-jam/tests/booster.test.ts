import { describe, expect, it } from "vitest";
import { ExtraBayBooster } from "../src/game/booster";
import { BayManager } from "../src/game/bayManager";

describe("ExtraBayBooster", () => {
  it("can be used once", () => {
    const bays = new BayManager(2);
    const booster = new ExtraBayBooster();
    expect(booster.canUse()).toBe(true);
    expect(booster.use(bays)).toBe(true);
    expect(bays.capacity).toBe(3);
    expect(booster.canUse()).toBe(false);
    expect(booster.use(bays)).toBe(false);
    expect(bays.capacity).toBe(3);
  });
});
