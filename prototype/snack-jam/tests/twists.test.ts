import { describe, expect, it } from "vitest";
import { GameController } from "../src/game/gameController";
import { loadLevel } from "../src/game/levelLoader";
import { ParkingGrid } from "../src/game/parkingGrid";

const t = (id: string, x: number, y: number, frozen = 0) => ({ id, x, y, facing: "N" as const, length: 1, frozen });

describe("snowed-in trucks", () => {
  it("cannot leave until enough trucks have left the lot", () => {
    const g = new ParkingGrid(3, 3, [], [t("a", 0, 0), t("b", 1, 0), t("c", 2, 0, 2)]);
    expect(g.exitBlock("c")).toBe("frozen");
    g.removeTruck("a");
    expect(g.exitBlock("c")).toBe("frozen");
    g.removeTruck("b");
    expect(g.exitBlock("c")).toBe(null);
  });

  it("tap reports snowed_in; with nothing else able to move the level is lost", () => {
    const c = GameController.fromLevel(
      loadLevel({
        id: 1, bays: 1, gridWidth: 2, gridHeight: 2,
        trucks: [
          { x: 0, y: 0, facing: "N", color: "red", capacity: 1, frozen: 1 },
          { x: 1, y: 0, facing: "N", color: "blue", capacity: 1, frozen: 1 },
          { x: 1, y: 1, facing: "S", color: "red", capacity: 1 },
        ],
        sand: { width: 1, columns: [["red", "red", "blue"]] }, tutorial: null,
      }),
    );
    expect(c.tapTruck("truck-0").reason).toBe("snowed_in");
    expect(c.tapTruck("truck-2").ok).toBe(true); // one truck out: both thaw
    expect(c.tapTruck("truck-0").ok).toBe(true);
    expect(c.tapTruck("truck-1").ok).toBe(true);
    expect(c.currentPhase).toBe("won");
    const stuck = GameController.fromLevel(
      loadLevel({
        id: 2, bays: 1, gridWidth: 2, gridHeight: 2,
        trucks: [{ x: 0, y: 0, facing: "N", color: "red", capacity: 1, frozen: 1 }],
        sand: { width: 1, columns: [["red"]] }, tutorial: null,
      }),
    );
    expect(stuck.currentPhase).toBe("lost");
  });
});

describe("tide", () => {
  const tide = { rows: 1, period: 2 };

  it("starts out, comes in after `period` exits, goes out after another `period`", () => {
    const g = new ParkingGrid(4, 3, [], [t("a", 0, 0), t("b", 1, 0), t("c", 2, 0), t("d", 3, 0)], tide);
    const seen: boolean[] = [g.tideIn()];
    for (const id of ["a", "b", "c", "d"]) {
      g.removeTruck(id);
      seen.push(g.tideIn());
    }
    expect(seen).toEqual([false, false, true, true, false]);
    expect(g.isFlooded(0, 2)).toBe(false);
  });

  it("a flooded row blocks paths through it and trucks standing in it", () => {
    const g = new ParkingGrid(3, 3, [], [t("a", 0, 0), t("b", 2, 0), { id: "s", x: 1, y: 1, facing: "S" as const, length: 1 }, { id: "w", x: 0, y: 2, facing: "W" as const, length: 1 }], tide);
    expect(g.canExitToBay("s")).toBe(true);
    expect(g.canExitToBay("w")).toBe(true);
    g.removeTruck("a");
    g.removeTruck("b");
    expect(g.tideIn()).toBe(true);
    expect(g.exitBlock("s")).toBe("flooded"); // its road south crosses the water
    expect(g.exitBlock("w")).toBe("flooded"); // it is standing in the water
  });

  it("clones keep the exit count, so search and undo see the same tide", () => {
    const g = new ParkingGrid(3, 3, [], [t("a", 0, 0), t("b", 1, 0)], tide);
    g.removeTruck("a");
    g.removeTruck("b");
    expect(g.clone().tideIn()).toBe(true);
  });

  it("loader validates tide, frozen and world", () => {
    const base = { id: 1, bays: 1, gridWidth: 2, gridHeight: 2, trucks: [], sand: { width: 0, columns: [] }, tutorial: null };
    expect(loadLevel({ ...base, tide: { rows: 1, period: 3 }, world: "beach" }).tide).toEqual({ rows: 1, period: 3 });
    expect(() => loadLevel({ ...base, tide: { rows: 2, period: 3 } })).toThrow(/tide.rows/);
    expect(() => loadLevel({ ...base, world: "moon" })).toThrow(/world/);
  });
});

describe("gates", () => {
  const level = (opens: number) =>
    loadLevel({
      id: 1, bays: 2, gridWidth: 2, gridHeight: 3,
      gates: [{ x: 0, y: 0, opens }],
      trucks: [
        { x: 0, y: 2, facing: "N", color: "red", capacity: 1 },
        { x: 1, y: 2, facing: "N", color: "blue", capacity: 1 },
      ],
      sand: { width: 1, columns: [["blue", "red"]] }, tutorial: null,
    });

  it("blocks the road until enough trucks have left, then opens", () => {
    const c = GameController.fromLevel(level(1));
    expect(c.tapTruck("truck-0").reason).toBe("gate_closed");
    expect(c.tapTruck("truck-1").ok).toBe(true);
    expect(c.tapTruck("truck-0").ok).toBe(true);
    expect(c.currentPhase).toBe("won");
  });

  it("a gate that never opens in time is a loss", () => {
    expect(GameController.fromLevel(level(5)).tapTruck("truck-1").ok).toBe(true);
    const c = GameController.fromLevel(level(5));
    c.tapTruck("truck-1");
    expect(c.currentPhase).toBe("lost");
  });

  it("cannot overlap a truck", () => {
    expect(() =>
      loadLevel({
        id: 1, bays: 1, gridWidth: 2, gridHeight: 2, gates: [{ x: 0, y: 0, opens: 1 }],
        trucks: [{ x: 0, y: 0, facing: "N", color: "red", capacity: 1 }],
        sand: { width: 1, columns: [["red"]] }, tutorial: null,
      }),
    ).toThrow(/overlaps/);
  });
});

describe("mystery trucks", () => {
  it("hide their dish until nothing stands in their road", () => {
    const c = GameController.fromLevel(
      loadLevel({
        id: 1, bays: 2, gridWidth: 1, gridHeight: 2,
        trucks: [
          { x: 0, y: 0, facing: "N", color: "red", capacity: 1 },
          { x: 0, y: 1, facing: "N", color: "blue", capacity: 1, hidden: true },
        ],
        sand: { width: 1, columns: [["red", "blue"]] }, tutorial: null,
      }),
    );
    expect(c.getSnapshot().trucks[1].hidden).toBe(true);
    c.tapTruck("truck-0");
    expect(c.getSnapshot().trucks[1].hidden).toBe(false);
  });
});
