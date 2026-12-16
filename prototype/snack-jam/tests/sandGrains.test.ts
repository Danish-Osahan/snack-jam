import { expect, it } from "vitest";
import { SiloSim } from "../src/ui/sandGrains";

it("pours out only the bottom unit and the rest settles on the floor", () => {
  let seed = 1;
  const rand = () => (seed = (seed * 16807) % 2147483647) / 2147483647;
  const sim = new SiloSim(10, 30, ["red", "blue", "red"], 6, rand);
  const blue = sim.count(1);
  const topRed = sim.count(2);

  const [poured] = sim.drain(1);
  for (let i = 0; i < 500; i++) sim.step(5);

  expect(sim.count(poured)).toBe(0);
  expect(sim.count(1)).toBe(blue);
  expect(sim.count(2)).toBe(topRed);
  expect(sim.units.map((u) => u.color)).toEqual(["blue", "red"]);
  expect(sim.active).toBe(false);
  for (let i = sim.cols; i < sim.cells.length; i++) {
    if (sim.cells[i] >= 0) expect(sim.cells[i - sim.cols]).toBeGreaterThanOrEqual(0);
  }
});
