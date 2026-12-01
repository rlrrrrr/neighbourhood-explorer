import { collectionBounds, type ChoroplethFeatureCollection } from "../map-view/choropleth";

function median(values: number[]): number {
  const sorted = values.toSorted((left, right) => left - right);

  return sorted[Math.floor(sorted.length / 2)];
}

/* Les quartiers sont les plus nombreux là où la ville est la plus dense : la médiane de
   leurs centres tombe au cœur urbain, quelle que soit la ville. */
export function urbanCoreCenter(collection: ChoroplethFeatureCollection): [number, number] | null {
  const centres = collection.features.flatMap((feature) => {
    const bounds = collectionBounds({ type: "FeatureCollection", features: [feature] });

    return bounds === null
      ? []
      : [[(bounds[0][0] + bounds[1][0]) / 2, (bounds[0][1] + bounds[1][1]) / 2]];
  });

  if (centres.length === 0) {
    return null;
  }

  return [
    median(centres.map(([longitude]) => longitude)),
    median(centres.map(([, latitude]) => latitude)),
  ];
}
