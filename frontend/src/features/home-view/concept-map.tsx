import { useLayoutEffect, useMemo, useState } from "react";
import { fbs } from "fbtee";
import { Map, MapGeoJSON, useMap } from "../../components/ui/map";
import { isDarkTheme, type ThemeName } from "../../app/theme";
import {
  selectFeaturesById,
  type ChoroplethFeatureCollection,
  type ChoroplethProperties,
} from "../map-view/choropleth";
import { ChoroplethLayers } from "../map-view/choropleth-layers";
import {
  buildSelectionPaint,
  readChoroplethColors,
  type ChoroplethColors,
} from "../map-view/choropleth-style";
import { useDocumentTheme } from "../map-view/use-document-theme";
import { ConceptDistrictNames } from "./concept-district-names";
import { ConceptMapCamera } from "./concept-map-camera";

/* Au-delà, l'aplat s'efface au profit d'un fond de carte qui n'existe pas ici. */
const MAX_ZOOM = 12.5;

interface ConceptMapProps {
  collection: ChoroplethFeatureCollection;
  metricKey: string;
  selectedNeighborhoodId: number | null;
  onSelectNeighborhood: (neighborhoodId: number) => void;
  describeHover: (properties: ChoroplethProperties) => string;
}

function gestureMessages() {
  const withModifier = fbs(
    "Maintiens Ctrl et fais défiler pour zoomer",
    "Hint shown when scrolling over the home page map on Windows and Linux",
  );

  return {
    "CooperativeGesturesHandler.WindowsHelpText": String(withModifier),
    "CooperativeGesturesHandler.MacHelpText": String(
      fbs(
        "Maintiens ⌘ et fais défiler pour zoomer",
        "Hint shown when scrolling over the home page map on macOS",
      ),
    ),
    "CooperativeGesturesHandler.MobileHelpText": String(
      fbs(
        "Déplace la carte avec deux doigts",
        "Hint shown when dragging the home page map with one finger",
      ),
    ),
  };
}

/* Vue à plat, sans fond de carte. Les gestes coopératifs laissent la page défiler :
   zoomer à la molette demande Ctrl, déplacer au doigt en demande deux. */
export function ConceptMap(props: ConceptMapProps) {
  const themeName = useDocumentTheme();

  return (
    <Map
      blank
      theme={isDarkTheme(themeName) ? "dark" : "light"}
      attributionControl={false}
      cooperativeGestures
      locale={gestureMessages()}
      maxZoom={MAX_ZOOM}
      dragRotate={false}
      pitchWithRotate={false}
      touchPitch={false}
      className="h-full w-full"
    >
      <ConceptMapLayers {...props} themeName={themeName} />
    </Map>
  );
}

function ConceptMapLayers({
  collection,
  metricKey,
  selectedNeighborhoodId,
  onSelectNeighborhood,
  describeHover,
  themeName,
}: ConceptMapProps & { themeName: ThemeName }) {
  const { map } = useMap();
  const [colors, setColors] = useState<ChoroplethColors | null>(null);

  const selection = useMemo(
    () => selectFeaturesById(collection, selectedNeighborhoodId),
    [collection, selectedNeighborhoodId],
  );

  useLayoutEffect(() => {
    if (map) {
      // getComputedStyle only reflects the new theme after React commits it to the DOM.
      // eslint-disable-next-line react-hooks/set-state-in-effect
      setColors(readChoroplethColors(map.getContainer()));
    }
  }, [map, themeName]);

  if (colors === null) {
    return null;
  }

  return (
    <>
      <ChoroplethLayers
        collection={collection}
        metricKey={metricKey}
        selectedCollection={null}
        colors={colors}
        onSelectNeighborhood={onSelectNeighborhood}
        describeHover={describeHover}
      />
      {selection.features.length > 0 && (
        <MapGeoJSON
          id="concept-selection"
          data={selection}
          fillPaint={false}
          linePaint={buildSelectionPaint(colors)}
        />
      )}
      <ConceptMapCamera collection={collection} />
      <ConceptDistrictNames collection={collection} />
    </>
  );
}
