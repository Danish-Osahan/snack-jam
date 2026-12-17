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
    length: 1,
    frozen: 0,
    hidden: false,
    filled: 0,
    bayIndex: null,
    departed: false,
    ...p,
  };
}

describe("evaluatePhase", () => {
  it("wins when every truck departed", () => {
    const trucks = [t({ id: "a", departed: true }), t({ id: "b", departed: true })];
    expect(
      evaluatePhase({ trucks, canDeploy: false, anyBayCanScoop: false, canUseExtraBay: false }),
    ).toBe("won");
  });

  it("stays playing when someone can deploy", () => {
    const trucks = [t({ id: "a" })];
    expect(
      evaluatePhase({ trucks, canDeploy: true, anyBayCanScoop: false, canUseExtraBay: false }),
    ).toBe("playing");
  });

  it("stays playing when a bay truck can scoop", () => {
    const trucks = [t({ id: "a", bayIndex: 0 })];
    expect(
      evaluatePhase({ trucks, canDeploy: false, anyBayCanScoop: true, canUseExtraBay: false }),
    ).toBe("playing");
  });

  it("stays playing when Extra Bay can unblock a deploy", () => {
    const trucks = [t({ id: "a", bayIndex: 0 }), t({ id: "b" })];
    expect(
      evaluatePhase({ trucks, canDeploy: false, anyBayCanScoop: false, canUseExtraBay: true }),
    ).toBe("playing");
  });

  it("loses when no deploy, no scoop, Extra Bay cannot help", () => {
    const trucks = [t({ id: "a", bayIndex: 0 }), t({ id: "b", bayIndex: 1 })];
    expect(
      evaluatePhase({ trucks, canDeploy: false, anyBayCanScoop: false, canUseExtraBay: false }),
    ).toBe("lost");
  });
});
