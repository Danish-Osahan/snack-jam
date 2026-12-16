import { describe, expect, it } from "vitest";
import { MAX_MOOD, VIP_MULT, replayCrowd, serve, startCrowd } from "../src/game/crowd";
import type { IngredientColor } from "../src/game/types";
import { GameController } from "../src/game/gameController";
import { hintLine, lineTips, solve } from "../src/game/solver";
import { LEVELS } from "../src/levels";

const colors: IngredientColor[] = ["red", "blue", "green", "red", "yellow"];

describe("crowd", () => {
  it("queues one customer per truck, same order for the same seed", () => {
    const a = startCrowd(colors, 7);
    expect([...a.queue].sort()).toEqual([...colors].sort());
    expect(startCrowd(colors, 7).queue).toEqual(a.queue);
  });

  it("front-of-queue serve is a match: bigger tip, mood up", () => {
    const s = startCrowd(colors, 1);
    const { state, result } = serve(s, s.queue[0]);
    expect(result.match).toBe(true);
    expect(result.tip).toBeGreaterThan(1);
    expect(state.mood).toBe(s.mood + 1);
    expect(state.queue.length).toBe(colors.length - 1);
  });

  it("serving someone further back still empties the queue, but mood drops", () => {
    const s = { queue: ["red", "blue"] as IngredientColor[], vip: [false, false], mood: 2, tips: 0, streak: 3 };
    const { state, result } = serve(s, "blue");
    expect(result).toEqual({ match: false, index: 1, tip: 1, vip: false, skippedVip: false });
    expect(state).toEqual({ queue: ["red"], vip: [false], mood: 1, tips: 1, streak: 0 });
  });

  it("every truck leaving empties the queue whatever the order", () => {
    const s = startCrowd(colors, 3);
    expect(replayCrowd(s, [...colors].reverse()).queue).toEqual([]);
  });

  it("mood is capped and a full crowd tips double", () => {
    const s = { queue: ["red", "red"] as IngredientColor[], vip: [false, false], mood: MAX_MOOD - 1, tips: 0, streak: 0 };
    const { state, result } = serve(s, "red");
    expect(state.mood).toBe(MAX_MOOD);
    expect(result.tip).toBe((2 + MAX_MOOD) * 2);
    expect(serve(state, "red").state.mood).toBe(MAX_MOOD);
  });

  it("one VIP from 5 trucks, never first or second in line, none below 5", () => {
    const s = startCrowd(colors, 7);
    expect(s.vip.filter(Boolean).length).toBe(1);
    expect(s.vip.indexOf(true)).toBeGreaterThanOrEqual(2);
    expect(startCrowd(colors.slice(0, 4), 7).vip).not.toContain(true);
  });

  it("VIP served at the front tips triple; skipping a VIP at the front costs 2 mood", () => {
    const s = { queue: ["red", "blue"] as IngredientColor[], vip: [true, false], mood: 2, tips: 0, streak: 0 };
    const hit = serve(s, "red");
    expect(hit.result).toMatchObject({ match: true, vip: true, tip: (2 + 3) * VIP_MULT });
    const miss = serve(s, "blue");
    expect(miss.result.skippedVip).toBe(true);
    expect(miss.state.mood).toBe(0);
    expect(miss.state.vip).toEqual([true]);
  });

  it("order-aware solve still wins and earns at least as many matches as the plain one", () => {
    const tally = (taps: string[], level: (typeof LEVELS)[number]) => {
      const c = GameController.fromLevel(level);
      let cs = startCrowd(level.trucks.map((t) => t.color), level.id);
      let matches = 0;
      for (const id of taps) {
        const color = (tid: string) => c.getSnapshot().trucks.find((t) => t.id === tid)!.color;
        const gone = c.tapTruck(id).events.filter((e) => e.type === "depart").map((e) => color(e.truckId));
        for (const g of gone) {
          const r = serve(cs, g);
          cs = r.state;
          if (r.result.match) matches++;
        }
      }
      expect(c.currentPhase).toBe("won");
      return matches;
    };
    let plain = 0;
    let aware = 0;
    for (const level of LEVELS.slice(0, 10)) {
      const c = GameController.fromLevel(level);
      plain += tally(solve(c)!, level);
      aware += tally(solve(c, 200_000, startCrowd(level.trucks.map((t) => t.color), level.id))!, level);
    }
    expect(aware).toBeGreaterThanOrEqual(plain);
  });

  it("hint line never earns fewer tips than the plain solver line", () => {
    for (const level of LEVELS.slice(10, 20)) {
      const c = GameController.fromLevel(level);
      const cs = startCrowd(level.trucks.map((t) => t.color), level.id);
      const best = hintLine(c, cs)!;
      expect(lineTips(c, cs, best)).toBeGreaterThanOrEqual(lineTips(c, cs, solve(c, 60_000)!));
    }
  });
});
