import { describe, expect, it } from "vitest";
import { ParkingGrid } from "../src/game/parkingGrid";
import type { TruckState } from "../src/game/types";

function truck(partial: Partial<TruckState> & Pick<TruckState, "id" | "x" | "y" | "facing">): TruckState {
  return {
    color: "red",
    capacity: 2,
    filled: 0,
    bayIndex: null,
    departed: false,
    ...partial,
  };
}

describe("ParkingGrid", () => {
  it("reports canExit when north-facing path is clear to top", () => {
    const grid = new ParkingGrid(3, 3, [], [
      truck({ id: "a", x: 1, y: 2, facing: "N" }),
    ]);
    expect(grid.canExitToBay("a")).toBe(true);
  });

  it("blocks exit when another truck is on the path", () => {
    const grid = new ParkingGrid(3, 3, [], [
      truck({ id: "a", x: 1, y: 2, facing: "N" }),
      truck({ id: "b", x: 1, y: 0, facing: "E", color: "blue" }),
    ]);
    expect(grid.canExitToBay("a")).toBe(false);
  });

  it("blocks exit when a blocker is on the path", () => {
    const grid = new ParkingGrid(3, 3, [{ x: 1, y: 1 }], [
      truck({ id: "a", x: 1, y: 2, facing: "N" }),
    ]);
    expect(grid.canExitToBay("a")).toBe(false);
  });

  it("rejects non-north exits off grid", () => {
    const grid = new ParkingGrid(3, 3, [], [
      truck({ id: "a", x: 2, y: 1, facing: "E" }),
    ]);
    expect(grid.canExitToBay("a")).toBe(false);
  });

  it("removeTruck frees the cell", () => {
    const grid = new ParkingGrid(3, 3, [], [
      truck({ id: "a", x: 1, y: 1, facing: "N" }),
      truck({ id: "b", x: 1, y: 2, facing: "N", color: "blue" }),
    ]);
    expect(grid.canExitToBay("b")).toBe(false);
    grid.removeTruck("a");
    expect(grid.canExitToBay("b")).toBe(true);
  });
});
