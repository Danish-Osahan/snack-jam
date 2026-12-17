import { describe, expect, it } from "vitest";
import { startCrowd } from "../src/game/crowd";
import { GameController } from "../src/game/gameController";
import { loadLevel } from "../src/game/levelLoader";
import type { IngredientColor } from "../src/game/types";

const COLORS: IngredientColor[] = ["red", "blue", "green"];

/** Three single trucks side by side facing N, one per color, all free to leave. */
function level(window: number | undefined, bays: number) {
  return loadLevel({
    id: 5, bays, gridWidth: 3, gridHeight: 1,
    trucks: COLORS.map((color, x) => ({ x, y: 0, facing: "N", color, capacity: 1 })),
    sand: { width: 3, columns: [["red"], ["blue"], ["green"]] }, tutorial: null,
    ...(window !== undefined ? { window } : {}),
  });
}

const queue = startCrowd(COLORS, 5).queue;
const idOf = (c: IngredientColor) => `truck-${COLORS.indexOf(c)}`;

describe("serving window", () => {
  it("a full truck waits in its bay until its customer reaches the window", () => {
    const c = GameController.fromLevel(level(1, 3));
    const last = queue[2];
    expect(c.tapTruck(idOf(last)).ok).toBe(true);
    let t = c.getSnapshot().trucks.find((x) => x.id === idOf(last))!;
    expect(t.filled).toBe(1);
    expect(t.departed).toBe(false); // full, but its customer is third in line

    const r1 = c.tapTruck(idOf(queue[1])); // also waits
    expect(r1.events.some((e) => e.type === "depart")).toBe(false);

    const r0 = c.tapTruck(idOf(queue[0])); // serves the front, then the others in turn
    expect(r0.events.filter((e) => e.type === "depart").map((e) => e.truckId)).toEqual(queue.map(idOf));
    t = c.getSnapshot().trucks.find((x) => x.id === idOf(last))!;
    expect(t.departed).toBe(true);
    expect(c.currentPhase).toBe("won");
  });

  it("bays clogged with waiting trucks lose the level", () => {
    const c = GameController.fromLevel(level(1, 1));
    expect(c.tapTruck(idOf(queue[2])).ok).toBe(true);
    c.useExtraBay();
    expect(c.tapTruck(idOf(queue[1])).ok).toBe(true);
    expect(c.currentPhase).toBe("lost");
    expect(c.getSnapshot().queue).toEqual(queue);
  });

  it("without a window any order leaves at once", () => {
    const c = GameController.fromLevel(level(undefined, 1));
    expect(c.tapTruck(idOf(queue[2])).events.some((e) => e.type === "depart")).toBe(true);
  });

  it("loader rejects a window below 1", () => {
    expect(() => level(0, 1)).toThrow();
  });
});
