import { collectionBounds, type ChoroplethFeatureCollection } from "../map-view/choropleth";

export type DistrictLabel = {
  name: string;
  longitude: number;
  latitude: number;
  area: number;
};

type Point = { x: number; y: number };

const LABEL_CHARACTER_WIDTH = 6.8;
const LABEL_PADDING = 8;
const LABEL_HEIGHT = 18;

/* Un nom par district, posé au centre moyen de ses quartiers pondéré par leur emprise.
   Les plus étendus viennent en premier. */
export function districtLabelCandidates(
  collection: ChoroplethFeatureCollection,
): readonly DistrictLabel[] {
  const totals = new Map<string, { longitude: number; latitude: number; area: number }>();

  for (const feature of collection.features) {
    const bounds = collectionBounds({ type: "FeatureCollection", features: [feature] });

    if (bounds === null) {
      continue;
    }

    const [[west, south], [east, north]] = bounds;
    const area = (east - west) * (north - south);

    const total = totals.get(feature.properties.districtName) ?? {
      longitude: 0,
      latitude: 0,
      area: 0,
    };

    totals.set(feature.properties.districtName, {
      longitude: total.longitude + ((west + east) / 2) * area,
      latitude: total.latitude + ((south + north) / 2) * area,
      area: total.area + area,
    });
  }

  return Array.from(totals)
    .flatMap(([name, total]) =>
      total.area > 0
        ? [
            {
              name,
              longitude: total.longitude / total.area,
              latitude: total.latitude / total.area,
              area: total.area,
            },
          ]
        : [],
    )
    .sort((left, right) => right.area - left.area);
}

/* Écarte les noms qui en recouvriraient un autre ou sortiraient de la carte. */
export function placeDistrictLabels(
  candidates: readonly DistrictLabel[],
  project: (label: DistrictLabel) => Point,
  size: { width: number; height: number },
): readonly DistrictLabel[] {
  const placed: Array<{ label: DistrictLabel; center: Point; width: number }> = [];

  for (const label of candidates) {
    const center = project(label);
    const width = label.name.length * LABEL_CHARACTER_WIDTH + LABEL_PADDING;

    const isInside =
      center.x - width / 2 >= 0 &&
      center.x + width / 2 <= size.width &&
      center.y - LABEL_HEIGHT / 2 >= 0 &&
      center.y + LABEL_HEIGHT / 2 <= size.height;

    const overlaps = placed.some(
      (other) =>
        Math.abs(other.center.x - center.x) < (other.width + width) / 2 &&
        Math.abs(other.center.y - center.y) < LABEL_HEIGHT,
    );

    if (isInside && !overlaps) {
      placed.push({ label, center, width });
    }
  }

  return placed.map((entry) => entry.label);
}
