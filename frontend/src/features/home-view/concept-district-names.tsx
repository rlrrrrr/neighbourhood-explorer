import { useEffect, useMemo, useState } from "react";
import { MapMarker, MarkerContent, useMap } from "../../components/ui/map";
import type { ChoroplethFeatureCollection } from "../map-view/choropleth";
import {
  districtLabelCandidates,
  placeDistrictLabels,
  type DistrictLabel,
} from "./district-labels";

export function ConceptDistrictNames({ collection }: { collection: ChoroplethFeatureCollection }) {
  const { map, isLoaded } = useMap();
  const [labels, setLabels] = useState<readonly DistrictLabel[]>([]);
  const candidates = useMemo(() => districtLabelCandidates(collection), [collection]);

  useEffect(() => {
    if (!map || !isLoaded) {
      return;
    }

    const place = () => {
      const container = map.getContainer();

      setLabels(
        placeDistrictLabels(candidates, (label) => map.project([label.longitude, label.latitude]), {
          width: container.clientWidth,
          height: container.clientHeight,
        }),
      );
    };

    place();
    map.on("moveend", place);

    return () => {
      map.off("moveend", place);
    };
  }, [map, isLoaded, candidates]);

  return labels.map((label) => (
    <MapMarker
      key={label.name}
      longitude={label.longitude}
      latitude={label.latitude}
      className="pointer-events-none"
    >
      <MarkerContent>
        <span className="home-district-name">{label.name}</span>
      </MarkerContent>
    </MapMarker>
  ));
}
