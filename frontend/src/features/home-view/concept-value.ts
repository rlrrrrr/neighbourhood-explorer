import { fbt } from "fbtee";
import { hasMetricValue, type ChoroplethProperties } from "../map-view/choropleth";
import type { MetricDefinition } from "../metrics/metric-api-schema";
import { formatMetricValue, localizedUnit } from "../metrics/metric-presentation";

export function formatNeighborhoodValue({
  properties,
  metric,
  locale,
}: {
  properties: ChoroplethProperties;
  metric: MetricDefinition;
  locale: string;
}): string {
  if (!hasMetricValue(properties)) {
    return String(fbt("Valeur indisponible", "A neighbourhood without a value on the home page"));
  }

  const value = formatMetricValue({
    value: properties.raw,
    locale,
    maximumFractionDigits: metric.displayPrecision,
  });

  return `${value} ${localizedUnit(metric.unit)}`;
}
