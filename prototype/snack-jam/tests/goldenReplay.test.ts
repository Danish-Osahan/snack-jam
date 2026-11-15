import { describe, expect, it } from "vitest";
import { GameController } from "../src/game/gameController";
import { getLevelById } from "../src/levels";
import golden from "./golden/level-01-clear.json";

describe("golden replay", () => {
  it("replays level 01", () => {
    const c = GameController.fromLevel(getLevelById(golden.levelId));
    for (const action of golden.actions) {
      if (action.type === "tap") {
        expect(c.tapTruck(action.truckId).ok).toBe(true);
      }
    }
    expect(c.getSnapshot().phase).toBe(golden.expectPhase);
  });
});
