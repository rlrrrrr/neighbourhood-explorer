import { useCallback } from "react";
import { DEFAULT_METRIC_KEY } from "../metrics/default-metric";
import { useCity } from "../metrics/use-city";
import { useMapData, type MapDataResult } from "../map-view/use-map-data";

export function useHomeMapData(metricKey: string = DEFAULT_METRIC_KEY): MapDataResult {
  const { state: city, reload: reloadCity } = useCity();

  const { state, reload } = useMapData({
    cityId: city.status === "ready" ? city.city.plateCode : null,
    metricKey,
    fallbackMetricKey: DEFAULT_METRIC_KEY,
  });

  const reloadAll = useCallback(() => {
    reloadCity();

    if (city.status === "ready") {
      reload();
    }
  }, [city.status, reload, reloadCity]);

  return { state: city.status === "error" ? city : state, reload: reloadAll };
}
