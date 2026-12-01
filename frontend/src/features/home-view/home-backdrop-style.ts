import type { LayerSpecification, LineLayerSpecification } from "maplibre-gl";
import { toMapLibreColor, zoomInterpolation } from "../map-view/choropleth-style";

export type BackdropColors = {
  water: string;
  roadMajor: string;
  roadMinor: string;
  shadow: string;
  boundary: string;
};

export type BackdropLayer = {
  id: string;
  type: LayerSpecification["type"];
  "source-layer"?: string;
};

type PaintProperty =
  | "background-opacity"
  | "fill-color"
  | "fill-opacity"
  | "line-color"
  | "line-opacity"
  | "line-width";

export type BackdropPaintChange = {
  layerId: string;
  property: PaintProperty;
  value: string | number | ReturnType<typeof zoomInterpolation>;
};

export type BackdropStyle = {
  paintChanges: readonly BackdropPaintChange[];
  hiddenLayerIds: readonly string[];
};

type RoadRank = "major" | "minor";

const ROAD_LOOK = {
  major: {
    opacity: 0.85,
    width: [
      [9, 1],
      [12, 3.2],
      [15, 7],
    ],
  },
  minor: {
    opacity: 0.4,
    width: [
      [9, 0.2],
      [12, 0.7],
      [15, 1.8],
    ],
  },
} as const;

const WATER_OPACITY = 0.45;
export const ROAD_SHADOW_PREFIX = "home-road-shadow-";

function isRoadLayer(layer: BackdropLayer): boolean {
  if (layer.type !== "line") {
    return false;
  }

  const sourceLayer = layer["source-layer"];

  return sourceLayer === "transportation" || (!sourceLayer && layer.id.startsWith("highway_"));
}

export function roadRank(layer: BackdropLayer): RoadRank | null {
  if (!isRoadLayer(layer) || /casing|rail|pier|path/.test(layer.id)) {
    return null;
  }

  if (/motorway|trunk|primary|major/.test(layer.id)) {
    return "major";
  }

  return /secondary|tertiary|minor|street|service/.test(layer.id) ? "minor" : null;
}

function isWaterFillLayer(layer: BackdropLayer): boolean {
  return layer.type === "fill" && (layer["source-layer"] ?? layer.id) === "water";
}

/* Il ne reste que le réseau de rues et l'eau : le sol disparaît pour que la ville flotte. */
export function buildBackdropStyle(
  layers: readonly BackdropLayer[],
  colors: BackdropColors,
): BackdropStyle {
  const paintChanges: BackdropPaintChange[] = [];
  const hiddenLayerIds: string[] = [];

  for (const layer of layers) {
    const layerId = layer.id;
    const rank = roadRank(layer);

    if (layer.type === "background") {
      paintChanges.push({ layerId, property: "background-opacity", value: 0 });
    } else if (isWaterFillLayer(layer)) {
      paintChanges.push(
        { layerId, property: "fill-color", value: colors.water },
        { layerId, property: "fill-opacity", value: WATER_OPACITY },
      );
    } else if (rank !== null) {
      const look = ROAD_LOOK[rank];
      const color = rank === "major" ? colors.roadMajor : colors.roadMinor;

      paintChanges.push(
        { layerId, property: "line-color", value: color },
        { layerId, property: "line-opacity", value: look.opacity },
        { layerId, property: "line-width", value: zoomInterpolation(look.width) },
      );
    } else if (!layerId.startsWith("geojson-")) {
      hiddenLayerIds.push(layerId);
    }
  }

  return { paintChanges, hiddenLayerIds };
}

/* Ombre portée des grands axes : la même géométrie, floutée et décalée vers le bas de l'écran. */
export function buildRoadShadowLayer(
  layer: LineLayerSpecification,
  color: string,
): LineLayerSpecification {
  return {
    ...layer,
    id: `${ROAD_SHADOW_PREFIX}${layer.id}`,
    paint: {
      "line-color": color,
      "line-opacity": 0.3,
      "line-width": zoomInterpolation([
        [9, 3],
        [12, 8],
        [15, 14],
      ]),
      "line-blur": zoomInterpolation([
        [9, 3],
        [12, 8],
        [15, 14],
      ]),
      "line-translate": [0, 14],
      "line-translate-anchor": "viewport",
    },
  };
}

export function readBackdropColors(root: HTMLElement): BackdropColors {
  const probe = root.ownerDocument.createElement("span");
  probe.setAttribute("aria-hidden", "true");
  probe.style.position = "absolute";
  probe.style.visibility = "hidden";
  root.appendChild(probe);

  const read = (name: string) => {
    probe.style.color = `var(${name})`;

    return toMapLibreColor(getComputedStyle(probe).color);
  };

  try {
    return {
      water: read("--map-water"),
      roadMajor: read("--map-road-major"),
      roadMinor: read("--map-road-minor"),
      shadow: read("--map-shadow"),
      boundary: read("--map-boundary"),
    };
  } finally {
    probe.remove();
  }
}
