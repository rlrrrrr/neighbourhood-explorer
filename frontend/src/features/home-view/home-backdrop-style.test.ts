import { describe, expect, it } from "vite-plus/test";
import {
  buildBackdropStyle,
  buildRoadShadowLayer,
  roadRank,
  type BackdropColors,
  type BackdropLayer,
} from "./home-backdrop-style";

const colors: BackdropColors = {
  water: "#222222",
  roadMajor: "#333333",
  roadMinor: "#444444",
  shadow: "#000000",
  boundary: "#666666",
};

const road = (id: string): BackdropLayer => ({
  id,
  type: "line",
  "source-layer": "transportation",
});

const layers: readonly BackdropLayer[] = [
  { id: "background", type: "background" },
  { id: "water", type: "fill", "source-layer": "water" },
  { id: "park", type: "fill", "source-layer": "park" },
  road("highway_major_casing"),
  road("highway_major_inner"),
  road("highway_minor"),
  road("railway"),
  { id: "place_city", type: "symbol", "source-layer": "place" },
];

describe("home backdrop style", () => {
  it("ranks the street network and ignores casings, rails and paths", () => {
    expect(roadRank(road("highway_motorway_inner"))).toBe("major");
    expect(roadRank(road("tunnel_motorway_inner"))).toBe("major");
    expect(roadRank(road("highway_minor"))).toBe("minor");
    expect(roadRank(road("highway_motorway_casing"))).toBeNull();
    expect(roadRank(road("highway_path"))).toBeNull();
    expect(roadRank(road("railway_transit"))).toBeNull();
    expect(roadRank({ id: "aeroway-runway", type: "line", "source-layer": "aeroway" })).toBeNull();
  });

  it("keeps only the water and the streets above a transparent ground", () => {
    const style = buildBackdropStyle(layers, colors);

    expect(style.hiddenLayerIds).toEqual(["park", "highway_major_casing", "railway", "place_city"]);
    expect(style.paintChanges).toContainEqual({
      layerId: "background",
      property: "background-opacity",
      value: 0,
    });
    expect(style.paintChanges).toContainEqual({
      layerId: "highway_major_inner",
      property: "line-color",
      value: colors.roadMajor,
    });
    expect(style.paintChanges).toContainEqual({
      layerId: "highway_minor",
      property: "line-color",
      value: colors.roadMinor,
    });
  });

  it("casts a shadow that reuses the geometry of the road below it", () => {
    const shadow = buildRoadShadowLayer(
      { id: "highway_major_inner", type: "line", source: "city", "source-layer": "transportation" },
      colors.shadow,
    );

    expect(shadow.id).toBe("home-road-shadow-highway_major_inner");
    expect(shadow.source).toBe("city");
    expect(shadow["source-layer"]).toBe("transportation");
    expect(shadow.paint?.["line-color"]).toBe(colors.shadow);
  });
});
