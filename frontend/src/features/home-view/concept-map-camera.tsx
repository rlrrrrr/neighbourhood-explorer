import { useCallback, useEffect, useMemo, type ReactNode } from "react";
import { fbs } from "fbtee";
import { Expand, Minus, Plus } from "lucide-react";
import { useMap } from "../../components/ui/map";
import { collectionBounds, type ChoroplethFeatureCollection } from "../map-view/choropleth";
import { mapCameraAnimationDuration } from "../map-view/map-camera-duration";
import { urbanCoreCenter } from "./concept-map-core";
import { conceptMapPadding } from "./concept-map-padding";

/* La ville entière serait illisible : la carte s'ouvre sur son cœur urbain. */
const NARROW_WIDTH = 640;
const NARROW_ZOOM_BOOST = 1.2;
const WIDE_ZOOM_BOOST = 0.9;

export function ConceptMapCamera({ collection }: { collection: ChoroplethFeatureCollection }) {
  const { map, isLoaded } = useMap();
  const bounds = useMemo(() => collectionBounds(collection), [collection]);
  const core = useMemo(() => urbanCoreCenter(collection), [collection]);
  const coreLongitude = core?.[0];
  const coreLatitude = core?.[1];
  const west = bounds?.[0][0];
  const south = bounds?.[0][1];
  const east = bounds?.[1][0];
  const north = bounds?.[1][1];

  const frameCity = useCallback(
    ({ duration, showWhole }: { duration: number; showWhole: boolean }) => {
      if (
        !map ||
        west === undefined ||
        south === undefined ||
        east === undefined ||
        north === undefined
      ) {
        return;
      }

      const { clientWidth } = map.getContainer();

      const padding = conceptMapPadding({
        width: clientWidth,
        isRightToLeft: document.documentElement.dir === "rtl",
      });

      const whole = map.cameraForBounds(
        [
          [west, south],
          [east, north],
        ],
        { padding, maxZoom: 11 },
      );

      if (whole?.center === undefined || whole.zoom === undefined) {
        return;
      }

      map.setMinZoom(whole.zoom - 0.3);

      if (showWhole || coreLongitude === undefined || coreLatitude === undefined) {
        map.easeTo({ center: whole.center, zoom: whole.zoom, duration });

        return;
      }

      const boost = clientWidth < NARROW_WIDTH ? NARROW_ZOOM_BOOST : WIDE_ZOOM_BOOST;
      map.easeTo({
        center: [coreLongitude, coreLatitude],
        zoom: whole.zoom + boost,
        offset: [(padding.left - padding.right) / 2, 0],
        duration,
      });
    },
    [map, west, south, east, north, coreLongitude, coreLatitude],
  );

  useEffect(() => {
    if (!map || !isLoaded) {
      return;
    }

    map.touchZoomRotate.disableRotation();
    map.keyboard.disableRotation();

    const frame = () => frameCity({ duration: 0, showWhole: false });

    frame();
    map.on("resize", frame);

    return () => {
      map.off("resize", frame);
    };
  }, [map, isLoaded, frameCity]);

  return (
    <div className="home-map-controls absolute end-4 top-4 z-10 flex flex-col overflow-hidden rounded-full bg-surface shadow-elevated sm:end-6 sm:top-6">
      <MapButton
        label={String(fbs("Zoomer", "Button zooming the home page map in"))}
        onClick={() => map?.zoomIn({ duration: mapCameraAnimationDuration() })}
      >
        <Plus aria-hidden="true" className="size-4" />
      </MapButton>
      <MapButton
        label={String(fbs("Dézoomer", "Button zooming the home page map out"))}
        onClick={() => map?.zoomOut({ duration: mapCameraAnimationDuration() })}
      >
        <Minus aria-hidden="true" className="size-4" />
      </MapButton>
      <MapButton
        label={String(fbs("Voir toute la ville", "Button framing the whole city on the home page"))}
        onClick={() => frameCity({ duration: mapCameraAnimationDuration(), showWhole: true })}
      >
        <Expand aria-hidden="true" className="size-4" />
      </MapButton>
    </div>
  );
}

function MapButton({
  label,
  onClick,
  children,
}: {
  label: string;
  onClick: () => void;
  children: ReactNode;
}) {
  return (
    <button
      type="button"
      aria-label={label}
      title={label}
      onClick={onClick}
      className="flex size-11 cursor-pointer items-center justify-center transition-colors duration-200 hover:bg-bg focus-visible:outline-2 focus-visible:-outline-offset-4 focus-visible:outline-accent"
    >
      {children}
    </button>
  );
}
