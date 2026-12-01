import { useEffect, useLayoutEffect, useState } from "react";
import { useMap } from "../../components/ui/map";
import type { ThemeName } from "../../app/theme";
import { HOME_CAMERA, HOME_CAMERA_ENTRANCE_MS } from "./home-camera";
import {
  buildBackdropStyle,
  buildRoadShadowLayer,
  readBackdropColors,
  roadRank,
  ROAD_SHADOW_PREFIX,
  type BackdropColors,
} from "./home-backdrop-style";
import { HomeBackdropOutlines } from "./home-backdrop-outlines";

export function HomeBackdropLayers({
  themeName,
  hasBasemap,
}: {
  themeName: ThemeName;
  hasBasemap: boolean;
}) {
  const { map, isLoaded } = useMap();
  const [colors, setColors] = useState<BackdropColors | null>(null);

  useLayoutEffect(() => {
    // getComputedStyle only reflects the new theme after React commits it to the DOM.
    // eslint-disable-next-line react-hooks/set-state-in-effect
    setColors(readBackdropColors(document.documentElement));
  }, [themeName]);

  useEffect(() => {
    if (!map || !isLoaded || colors === null) {
      return;
    }

    const layers = map
      .getStyle()
      .layers.filter((layer) => !layer.id.startsWith(ROAD_SHADOW_PREFIX));

    const style = buildBackdropStyle(layers, colors);

    for (const change of style.paintChanges) {
      map.setPaintProperty(change.layerId, change.property, change.value);
    }

    for (const layerId of style.hiddenLayerIds) {
      map.setLayoutProperty(layerId, "visibility", "none");
    }

    const majorRoads = layers.flatMap((layer) =>
      layer.type === "line" && roadRank(layer) === "major" ? [layer] : [],
    );

    const firstRoad = layers.find((layer) => roadRank(layer) !== null);

    for (const road of majorRoads) {
      map.addLayer(buildRoadShadowLayer(road, colors.shadow), firstRoad?.id);
    }

    return () => {
      for (const road of majorRoads) {
        const shadowId = `${ROAD_SHADOW_PREFIX}${road.id}`;

        if (map.style !== undefined && map.getLayer(shadowId)) {
          map.removeLayer(shadowId);
        }
      }
    };
  }, [map, isLoaded, colors]);

  useEffect(() => {
    if (!map) {
      return;
    }

    const top = Math.round(map.getContainer().clientHeight * 0.34);
    const reducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;

    map.easeTo({
      ...HOME_CAMERA,
      padding: { top, bottom: 0, left: 0, right: 0 },
      duration: reducedMotion ? 0 : HOME_CAMERA_ENTRANCE_MS,
    });
  }, [map]);

  if (hasBasemap || colors === null) {
    return null;
  }

  return <HomeBackdropOutlines color={colors.boundary} />;
}
