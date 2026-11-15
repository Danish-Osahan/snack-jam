import { describe, expect, it } from "vitest";
import { SandSim } from "../src/game/sandSim";
import { scoopFromColumn } from "../src/game/scoop";

describe("scoopFromColumn", () => {
  it("scoops contiguous bottom run matching truck color up to capacity", () => {
    const sand = SandSim.fromColumns([["red", "red", "blue"]]);
    const result = scoopFromColumn(sand, 0, "red", 2);
    expect(result.scooped).toBe(2);
    expect(sand.getColumn(0)).toEqual(["blue"]);
  });

  it("scoops only the matching bottom run, not through other colors", () => {
    const sand = SandSim.fromColumns([["red", "blue", "red"]]);
    const result = scoopFromColumn(sand, 0, "red", 3);
    expect(result.scooped).toBe(1);
    expect(sand.getColumn(0)).toEqual(["blue", "red"]);
  });

  it("scoops zero when bottom color mismatches", () => {
    const sand = SandSim.fromColumns([["blue", "red"]]);
    const result = scoopFromColumn(sand, 0, "red", 2);
    expect(result.scooped).toBe(0);
    expect(sand.getColumn(0)).toEqual(["blue", "red"]);
  });

  it("scoops zero on empty column", () => {
    const sand = SandSim.fromColumns([[]]);
    const result = scoopFromColumn(sand, 0, "red", 2);
    expect(result.scooped).toBe(0);
  });

  it("does not scoop more than capacityRemaining", () => {
    const sand = SandSim.fromColumns([["green", "green", "green"]]);
    const result = scoopFromColumn(sand, 0, "green", 1);
    expect(result.scooped).toBe(1);
    expect(sand.getColumn(0)).toEqual(["green", "green"]);
  });
});
