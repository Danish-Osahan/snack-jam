import { describe, expect, it } from "vitest";
import { GameController } from "../src/game/gameController";
import { loadLevel } from "../src/game/levelLoader";
import level01 from "../src/levels/level-01.json";

describe("GameController", () => {
  it("clears level 01 in one tap", () => {
    const c = GameController.fromLevel(loadLevel(level01));
    const truckId = c.getSnapshot().trucks[0].id;
    expect(truckId).toBe("truck-0");
    const res = c.tapTruck(truckId);
    expect(res.ok).toBe(true);
    const snap = c.getSnapshot();
    expect(snap.phase).toBe("won");
    expect(snap.trucks[0].departed).toBe(true);
    expect(snap.sand[0]).toEqual([]);
  });

  it("rejects tap when bays are full", () => {
    const level = loadLevel({
      id: 99,
      bays: 1,
      gridWidth: 2,
      gridHeight: 2,
      trucks: [
        { x: 0, y: 1, facing: "N", color: "red", capacity: 3 },
        { x: 1, y: 1, facing: "N", color: "blue", capacity: 1 },
      ],
      blockers: [],
      sand: { width: 1, columns: [["green"]] },
      tutorial: null,
    });
    const c = GameController.fromLevel(level);
    const ids = c.getSnapshot().trucks.map((t) => t.id);
    expect(c.tapTruck(ids[0]).ok).toBe(true);
    // red capacity 3 but only green sand → cannot scoop, still in bay
    expect(c.tapTruck(ids[1]).ok).toBe(false);
    expect(c.tapTruck(ids[1]).reason).toBe("bays_full");
  });

  it("extra bay allows another deploy", () => {
    const level = loadLevel({
      id: 98,
      bays: 1,
      gridWidth: 2,
      gridHeight: 2,
      trucks: [
        { x: 0, y: 1, facing: "N", color: "red", capacity: 3 },
        { x: 1, y: 1, facing: "N", color: "blue", capacity: 1 },
      ],
      blockers: [],
      sand: {
        width: 2,
        columns: [["green"], ["blue"]],
      },
      tutorial: null,
    });
    const c = GameController.fromLevel(level);
    const ids = c.getSnapshot().trucks.map((t) => t.id);
    expect(c.tapTruck(ids[0]).ok).toBe(true);
    expect(c.useExtraBay()).toBe(true);
    expect(c.tapTruck(ids[1]).ok).toBe(true);
  });
});
