import { describe, expect, it } from "vitest";
import { SandSim } from "../src/game/sandSim";

describe("SandSim", () => {
  it("stores columns bottom→top", () => {
    const sim = SandSim.fromColumns([["red", "blue"]]);
    expect(sim.getColumn(0)).toEqual(["red", "blue"]);
  });

  it("falls unsupported cells down within a column", () => {
    const sim = SandSim.fromColumns([[]]);
    sim.setCell(0, 2, "green");
    sim.settle();
    expect(sim.getColumn(0)).toEqual(["green"]);
  });

  it("settle is idempotent when already packed", () => {
    const sim = SandSim.fromColumns([["red", "blue", "green"]]);
    sim.settle();
    expect(sim.getColumn(0)).toEqual(["red", "blue", "green"]);
  });

  it("clone deep-copies columns", () => {
    const a = SandSim.fromColumns([["red"]]);
    const b = a.clone();
    b.setCell(0, 1, "blue");
    b.settle();
    expect(a.getColumn(0)).toEqual(["red"]);
    expect(b.getColumn(0)).toEqual(["red", "blue"]);
  });

  it("width matches column count", () => {
    const sim = SandSim.fromColumns([["red"], ["blue"], []]);
    expect(sim.width).toBe(3);
  });

  it("rejects out-of-range column access", () => {
    const sim = SandSim.fromColumns([["red"]]);
    expect(() => sim.getColumn(2)).toThrow();
  });
});
