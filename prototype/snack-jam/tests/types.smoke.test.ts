import { describe, expect, it } from "vitest";
import { INGREDIENT_HEX } from "../src/colors";

describe("palette", () => {
  it("defines five ingredient colors", () => {
    expect(Object.keys(INGREDIENT_HEX)).toHaveLength(5);
  });
});
