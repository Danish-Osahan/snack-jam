import { describe, expect, it } from "vitest";
import { loadLevel } from "../src/game/levelLoader";
import level01 from "../src/levels/level-01.json";

describe("loadLevel", () => {
  it("accepts level 01", () => {
    const level = loadLevel(level01);
    expect(level.id).toBe(1);
    expect(level.sand.width).toBe(2);
  });

  it("rejects sand width mismatch", () => {
    expect(() =>
      loadLevel({
        ...level01,
        sand: { width: 3, columns: [["red"], []] },
      }),
    ).toThrow(/sand\.width/);
  });

  it("rejects truck outside grid", () => {
    expect(() =>
      loadLevel({
        ...level01,
        trucks: [{ x: 9, y: 0, facing: "N", color: "red", capacity: 1 }],
      }),
    ).toThrow(/outside grid/);
  });

  it("rejects sand.width < bays", () => {
    expect(() =>
      loadLevel({
        ...level01,
        bays: 3,
        sand: { width: 2, columns: [["red"], []] },
      }),
    ).toThrow(/sand\.width must be >= bays/);
  });
});
