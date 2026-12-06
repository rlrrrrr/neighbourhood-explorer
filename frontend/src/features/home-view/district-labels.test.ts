import { describe, expect, it } from "vite-plus/test";
import type { ChoroplethFeatureCollection } from "../map-view/choropleth";
import { districtLabelCandidates, placeDistrictLabels } from "./district-labels";

function square(districtName: string, west: number, south: number, size: number) {
  return {
    type: "Feature" as const,
    geometry: {
      type: "Polygon" as const,
      coordinates: [
        [
          [west, south],
          [west + size, south],
          [west + size, south + size],
          [west, south + size],
          [west, south],
        ],
      ],
    },
    properties: {
      id: 1,
      name: "Quartier",
      districtName,
      raw: null,
      normalized: null,
      qualityFlag: null,
    },
  };
}

const COLLECTION: ChoroplethFeatureCollection = {
  type: "FeatureCollection",
  features: [square("Petit", 0, 0, 1), square("Grand", 10, 10, 2), square("Grand", 12, 10, 2)],
};

describe("districtLabelCandidates", () => {
  it("places one name per district, largest first, at the weighted centre", () => {
    const candidates = districtLabelCandidates(COLLECTION);

    expect(candidates.map((candidate) => candidate.name)).toEqual(["Grand", "Petit"]);
    expect(candidates[0]).toMatchObject({ longitude: 12, latitude: 11 });
  });
});

describe("placeDistrictLabels", () => {
  const candidates = districtLabelCandidates(COLLECTION);
  const size = { width: 400, height: 200 };

  it("drops a name that would cover a larger one", () => {
    const placed = placeDistrictLabels(candidates, () => ({ x: 200, y: 100 }), size);

    expect(placed.map((label) => label.name)).toEqual(["Grand"]);
  });

  it("drops a name that would leave the map", () => {
    const placed = placeDistrictLabels(candidates, () => ({ x: 2, y: 100 }), size);

    expect(placed).toEqual([]);
  });
});
