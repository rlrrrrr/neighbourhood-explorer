import { describe, expect, it } from "vite-plus/test";
import { conceptMapPadding } from "./concept-map-padding";

describe("conceptMapPadding", () => {
  it("uses an even margin when the panel sits under the map", () => {
    expect(conceptMapPadding({ width: 390, isRightToLeft: false })).toEqual({
      top: 16,
      bottom: 16,
      left: 16,
      right: 16,
    });
  });

  it("keeps the city clear of the panel on wide screens", () => {
    expect(conceptMapPadding({ width: 1440, isRightToLeft: false }).left).toBe(536);
    expect(conceptMapPadding({ width: 1024, isRightToLeft: false }).left).toBe(392);
  });

  it("mirrors the panel side in right-to-left layouts", () => {
    expect(conceptMapPadding({ width: 1440, isRightToLeft: true }).right).toBe(536);
  });
});
