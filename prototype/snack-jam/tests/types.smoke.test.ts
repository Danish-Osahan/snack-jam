import { describe, expect, it } from "vitest";
import { INGREDIENT } from "../src/colors";

describe("palette", () => {
  it("defines five ingredient colors", () => {
    expect(Object.keys(INGREDIENT)).toHaveLength(5);
  });
});
