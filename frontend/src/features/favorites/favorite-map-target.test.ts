import { describe, expect, it } from "vite-plus/test";
import { neighborhoodIdFromFavoriteTarget } from "./favorite-map-target";

describe("neighborhoodIdFromFavoriteTarget", () => {
  it("accepts a positive admin_area id", () => {
    expect(neighborhoodIdFromFavoriteTarget("40512")).toBe(40512);
  });

  it("rejects ids that cannot address a neighborhood on the map", () => {
    expect(neighborhoodIdFromFavoriteTarget("0")).toBeNull();
    expect(neighborhoodIdFromFavoriteTarget("-1")).toBeNull();
    expect(neighborhoodIdFromFavoriteTarget("12.5")).toBeNull();
    expect(neighborhoodIdFromFavoriteTarget("uavt:40512")).toBeNull();
    expect(neighborhoodIdFromFavoriteTarget("9007199254740993")).toBeNull();
  });
});
