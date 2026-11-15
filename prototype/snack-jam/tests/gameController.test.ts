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
    // sand.width > bays so Extra Bay keeps phase playing; tap still hits bays_full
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
      sand: { width: 2, columns: [["green"], ["yellow"]] },
      tutorial: null,
    });
    const c = GameController.fromLevel(level);
    const ids = c.getSnapshot().trucks.map((t) => t.id);
    expect(c.tapTruck(ids[0]).ok).toBe(true);
    expect(c.getSnapshot().phase).toBe("playing");
    // red capacity 3 but only green sand → cannot scoop, still in bay
    const blocked = c.tapTruck(ids[1]);
    expect(blocked.ok).toBe(false);
    expect(blocked.reason).toBe("bays_full");
  });

  it("soft-locks to lost when bays full, no scoop, Extra Bay cannot help (sand full-width)", () => {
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
    const snap = c.getSnapshot();
    // path-clear blue is blocked by full bays; Extra Bay would exceed sand.width
    expect(snap.extraBayAvailable).toBe(false);
    expect(c.useExtraBay()).toBe(false);
    expect(snap.phase).toBe("lost");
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
    // soft-lock is avoidable via Extra Bay while capacity < sand.width
    expect(c.getSnapshot().phase).toBe("playing");
    expect(c.getSnapshot().extraBayAvailable).toBe(true);
    expect(c.useExtraBay()).toBe(true);
    expect(c.tapTruck(ids[1]).ok).toBe(true);
  });

  it("refuses Extra Bay once capacity reaches sand.width", () => {
    const level = loadLevel({
      id: 97,
      bays: 2,
      gridWidth: 2,
      gridHeight: 2,
      trucks: [
        { x: 0, y: 1, facing: "N", color: "red", capacity: 1 },
        { x: 1, y: 1, facing: "N", color: "blue", capacity: 1 },
      ],
      blockers: [],
      sand: { width: 2, columns: [["red"], ["blue"]] },
      tutorial: null,
    });
    const c = GameController.fromLevel(level);
    expect(c.getSnapshot().extraBayAvailable).toBe(false);
    expect(c.useExtraBay()).toBe(false);
    expect(c.getSnapshot().bayCapacity).toBe(2);
  });
});
