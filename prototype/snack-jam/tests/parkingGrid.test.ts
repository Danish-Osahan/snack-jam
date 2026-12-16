import { describe, expect, it } from "vitest";
import { ParkingGrid, truckCells } from "../src/game/parkingGrid";
import type { Facing } from "../src/game/types";

function truck(id: string, x: number, y: number, facing: Facing, length: 1 | 2 = 1) {
  return { id, x, y, facing, length };
}

describe("ParkingGrid", () => {
  it("lets a truck out when the way to the edge is clear", () => {
    const grid = new ParkingGrid(3, 3, [], [truck("a", 1, 2, "N")]);
    expect(grid.canExitToBay("a")).toBe(true);
  });

  it("blocks exit when another truck is on the path", () => {
    const grid = new ParkingGrid(3, 3, [], [truck("a", 1, 2, "N"), truck("b", 1, 0, "E")]);
    expect(grid.canExitToBay("a")).toBe(false);
  });

  it("blocks exit when a blocker is on the path", () => {
    const grid = new ParkingGrid(3, 3, [{ x: 1, y: 1 }], [truck("a", 1, 2, "N")]);
    expect(grid.canExitToBay("a")).toBe(false);
  });

  it("allows exits off every edge", () => {
    const grid = new ParkingGrid(3, 3, [], [
      truck("e", 1, 0, "E"),
      truck("w", 1, 1, "W"),
      truck("s", 1, 2, "S"),
    ]);
    expect(grid.movable().sort()).toEqual(["e", "s", "w"]);
  });

  it("a long truck occupies the cell behind its front", () => {
    expect(truckCells(truck("a", 1, 0, "N", 2))).toEqual([
      { x: 1, y: 0 },
      { x: 1, y: 1 },
    ]);
    // b drives west along row 1 and hits a's tail at (1,1)
    const grid = new ParkingGrid(3, 3, [], [truck("a", 1, 0, "N", 2), truck("b", 2, 1, "W")]);
    expect(grid.canExitToBay("b")).toBe(false);
    expect(grid.canExitToBay("a")).toBe(true);
  });

  it("removeTruck frees the cell", () => {
    const grid = new ParkingGrid(3, 3, [], [truck("a", 1, 1, "N"), truck("b", 1, 2, "N")]);
    expect(grid.canExitToBay("b")).toBe(false);
    grid.removeTruck("a");
    expect(grid.canExitToBay("b")).toBe(true);
  });
});
