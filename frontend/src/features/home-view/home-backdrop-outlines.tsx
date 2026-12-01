import { MapGeoJSON } from "../../components/ui/map";
import { useHomeMapData } from "./use-home-map-data";

/* Sans fond de carte configuré, les contours des quartiers suffisent à dessiner la ville. */
export function HomeBackdropOutlines({ color }: { color: string }) {
  const { state } = useHomeMapData();

  if (state.status !== "ready") {
    return null;
  }

  return (
    <MapGeoJSON
      id="home-neighborhoods"
      data={state.data.collection}
      fillPaint={false}
      linePaint={{ "line-color": color, "line-width": 0.9, "line-opacity": 0.45 }}
    />
  );
}
