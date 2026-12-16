import { describe, expect, it } from "vitest";
import { GameController } from "../src/game/gameController";
import { loadLevel } from "../src/game/levelLoader";
import { solve } from "../src/game/solver";
import type { IngredientColor } from "../src/game/types";

type T = [x: number, color: IngredientColor, capacity: number];

/** Trucks side by side on one row, all facing north, so every one can always leave. */
function level(bays: number, trucks: T[], columns: IngredientColor[][]) {
  return loadLevel({
    id: 99,
    bays,
    gridWidth: 4,
    gridHeight: 1,
    trucks: trucks.map(([x, color, capacity]) => ({ x, y: 0, facing: "N", color, capacity })),
    blockers: [],
    sand: { width: columns.length, columns },
    tutorial: null,
  });
}

describe("GameController (Rules v2)", () => {
  it("a parked truck scoops its color from the bottom of any pile", () => {
    const c = GameController.fromLevel(level(1, [[0, "red", 3]], [["blue"], ["red", "red"], ["red"]]));
    const res = c.tapTruck("truck-0");
    expect(res.events.map((e) => [e.type, e.pile, e.count])).toEqual([
      ["park", -1, 0],
      ["scoop", 1, 2],
      ["scoop", 2, 1],
      ["depart", -1, 0],
    ]);
    expect(c.getSnapshot().phase).toBe("won");
    expect(c.getSnapshot().sand).toEqual([["blue"], [], []]);
  });

  it("a truck waits in its bay until another truck uncovers its color", () => {
    const c = GameController.fromLevel(
      level(2, [[0, "red", 2], [1, "green", 1]], [["green", "red", "red"]]),
    );
    c.tapTruck("truck-0");
    let snap = c.getSnapshot();
    expect(snap.trucks[0]).toMatchObject({ bayIndex: 0, filled: 0, departed: false });
    expect(snap.phase).toBe("playing");

    const res = c.tapTruck("truck-1");
    // green scoops and leaves, which exposes red for the truck that was waiting
    expect(res.events.map((e) => `${e.type}:${e.truckId}`)).toEqual([
      "park:truck-1",
      "scoop:truck-1",
      "depart:truck-1",
      "scoop:truck-0",
      "depart:truck-0",
    ]);
    snap = c.getSnapshot();
    expect(snap.phase).toBe("won");
  });

  it("rejects a tap when bays are full, and Extra Bay keeps the game alive once", () => {
    const c = GameController.fromLevel(
      level(1, [[0, "red", 2], [1, "green", 1]], [["green", "red", "red"]]),
    );
    expect(c.tapTruck("truck-0").ok).toBe(true);
    expect(c.getSnapshot().phase).toBe("playing"); // Extra Bay can still help
    expect(c.tapTruck("truck-1")).toMatchObject({ ok: false, reason: "bays_full" });
    expect(c.legalTaps()).toEqual([]);

    expect(c.useExtraBay()).toBe(true);
    expect(c.useExtraBay()).toBe(false);
    expect(c.getSnapshot().extraBayAvailable).toBe(false);
    expect(c.tapTruck("truck-1").ok).toBe(true);
    expect(c.getSnapshot().phase).toBe("won");
  });

  it("is lost when bays are full, nothing can scoop and Extra Bay is spent", () => {
    const c = GameController.fromLevel(
      level(1, [[0, "red", 1], [1, "blue", 1], [2, "green", 1]], [["green", "red", "blue"]]),
    );
    c.tapTruck("truck-0");
    c.useExtraBay();
    c.tapTruck("truck-1");
    expect(c.getSnapshot().phase).toBe("lost");
  });

  it("rejects a blocked truck", () => {
    const c = GameController.fromLevel(
      loadLevel({
        id: 98,
        bays: 2,
        gridWidth: 2,
        gridHeight: 1,
        trucks: [
          { x: 0, y: 0, facing: "E", color: "red", capacity: 1 },
          { x: 1, y: 0, facing: "N", color: "blue", capacity: 1 },
        ],
        blockers: [],
        sand: { width: 1, columns: [["red", "blue"]] },
        tutorial: null,
      }),
    );
    expect(c.tapTruck("truck-0")).toMatchObject({ ok: false, reason: "path_blocked" });
    expect(c.legalTaps()).toEqual(["truck-1"]);
  });

  it("undo restores the previous state, including out of a lost state", () => {
    const c = GameController.fromLevel(level(1, [[0, "red", 1], [1, "green", 1]], [["green", "red"]]));
    c.useExtraBay(); // spend it so the wrong move below is a real loss
    const before = c.getSnapshot();
    c.tapTruck("truck-0");
    c.tapTruck("truck-1"); // fine: green leaves, red follows
    expect(c.getSnapshot().phase).toBe("won");
    c.undo();
    c.undo();
    expect(c.getSnapshot()).toEqual(before);
    c.undo();
    expect(c.getSnapshot().canUndo).toBe(false);
    expect(c.undo()).toBe(false);
  });

  it("clone is independent of the original", () => {
    const c = GameController.fromLevel(level(2, [[0, "red", 1]], [["red"]]));
    const copy = c.clone();
    copy.tapTruck("truck-0");
    expect(copy.currentPhase).toBe("won");
    expect(c.currentPhase).toBe("playing");
    expect(c.getSnapshot().sand).toEqual([["red"]]);
  });
});

describe("solve", () => {
  it("finds the order that digs out a buried color", () => {
    const c = GameController.fromLevel(
      level(1, [[0, "red", 2], [1, "green", 1]], [["green", "red", "red"]]),
    );
    expect(solve(c)).toEqual(["truck-1", "truck-0"]);
  });

  it("returns null from a dead position and [] from a won one", () => {
    const c = GameController.fromLevel(
      level(1, [[0, "red", 2], [1, "green", 1]], [["green", "red", "red"]]),
    );
    c.tapTruck("truck-0"); // bay taken by a truck that cannot fill; only a booster helps
    expect(solve(c)).toBeNull();
    c.undo();
    c.tapTruck("truck-1");
    c.tapTruck("truck-0");
    expect(solve(c)).toEqual([]);
  });
});
