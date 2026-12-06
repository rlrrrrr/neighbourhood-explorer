import { describe, expect, it } from "vite-plus/test";
import type { ChoroplethFeatureCollection } from "../map-view/choropleth";
import { urbanCoreCenter } from "./concept-map-core";

function square(west: number, south: number) {
  return {
    type: "Feature" as const,
    geometry: {
      type: "Polygon" as const,
      coordinates: [
        [
          [west, south],
          [west + 1, south],
          [west + 1, south + 1],
          [west, south + 1],
          [west, south],
        ],
      ],
    },
    properties: {
      id: 1,
      name: "Quartier",
      districtName: "District",
      raw: null,
      normalized: null,
      qualityFlag: null,
    },
  };
}

describe("urbanCoreCenter", () => {
  it("lands where neighbourhoods cluster, ignoring a remote one", () => {
    const collection: ChoroplethFeatureCollection = {
      type: "FeatureCollection",
      features: [square(0, 0), square(1, 1), square(100, 100)],
    };

    expect(urbanCoreCenter(collection)).toEqual([1.5, 1.5]);
  });

  it("has no centre without neighbourhoods", () => {
    expect(urbanCoreCenter({ type: "FeatureCollection", features: [] })).toBeNull();
  });
});
