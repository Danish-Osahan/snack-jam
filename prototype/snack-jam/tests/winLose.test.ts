import { describe, expect, it } from "vitest";
import { evaluatePhase } from "../src/game/winLose";
import type { TruckState } from "../src/game/types";

function t(p: Partial<TruckState> & { id: string }): TruckState {
  return {
    x: 0,
    y: 0,
    facing: "N",
    color: "red",
    capacity: 2,
    filled: 0,
    bayIndex: null,
    departed: false,
    ...p,
  };
}

describe("evaluatePhase", () => {
  it("wins when every truck departed", () => {
    const trucks = [t({ id: "a", departed: true }), t({ id: "b", departed: true })];
    expect(evaluatePhase({ trucks, baysFull: true, anyParkingCanExit: false, anyBayCanScoop: false })).toBe(
      "won",
    );
  });

  it("stays playing when someone can exit", () => {
    const trucks = [t({ id: "a" })];
    expect(
      evaluatePhase({ trucks, baysFull: false, anyParkingCanExit: true, anyBayCanScoop: false }),
    ).toBe("playing");
  });

  it("loses when bays full, nobody can scoop, nobody can exit, trucks remain", () => {
    const trucks = [t({ id: "a", bayIndex: 0 }), t({ id: "b", bayIndex: 1 })];
    expect(
      evaluatePhase({ trucks, baysFull: true, anyParkingCanExit: false, anyBayCanScoop: false }),
    ).toBe("lost");
  });
});
