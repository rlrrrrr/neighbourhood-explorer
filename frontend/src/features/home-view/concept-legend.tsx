import { useLocaleContext } from "fbtee";
import { hasMetricValue, type ChoroplethFeatureCollection } from "../map-view/choropleth";
import { buildLegendStops, LEGEND_SWATCH_CLASSES } from "../map-view/choropleth-legend";
import type { MetricDefinition } from "../metrics/metric-api-schema";
import { formatMetricValue, localizedUnit, shortLicense } from "../metrics/metric-presentation";

export function ConceptLegend({
  metric,
  collection,
}: {
  metric: MetricDefinition;
  collection: ChoroplethFeatureCollection;
}) {
  const { locale } = useLocaleContext();
  const stops = buildLegendStops(collection);

  const hasMissingValue = collection.features.some(
    (feature) => !hasMetricValue(feature.properties),
  );

  const format = (value: number | null | undefined) =>
    value === null || value === undefined
      ? "—"
      : formatMetricValue({ value, locale, maximumFractionDigits: metric.displayPrecision });

  const description =
    metric.translations.find((translation) => translation.locale === locale.slice(0, 2)) ??
    metric.translations.find((translation) => translation.locale === "fr");

  return (
    <div className="metric-caption-enter flex flex-col gap-4" key={metric.key}>
      <div>
        <div aria-hidden="true" className="flex h-3 overflow-hidden rounded-full">
          {LEGEND_SWATCH_CLASSES.map((swatch) => (
            <span key={swatch} className={`flex-1 ${swatch}`} />
          ))}
        </div>
        <div className="mt-2 flex justify-between gap-4 text-sm">
          <span>
            <span className="block font-semibold">
              <fbt desc="Low end of the map legend on the home page">Moins</fbt>
            </span>
            <span className="text-text-secondary tabular-nums">{format(stops[0])}</span>
          </span>
          <span className="text-end">
            <span className="block font-semibold">
              <fbt desc="High end of the map legend on the home page">Plus</fbt>
            </span>
            <span className="text-text-secondary tabular-nums">{format(stops.at(-1))}</span>
          </span>
        </div>
        <p className="mt-1 mb-0 text-center text-xs text-text-secondary">
          {localizedUnit(metric.unit)}
        </p>
        {hasMissingValue && (
          <p className="mt-3 flex items-center gap-2 text-xs text-text-secondary">
            <span aria-hidden="true" className="no-data-pattern h-3 w-6 rounded-full" />
            <fbt desc="Legend entry of neighbourhoods without a value on the home page">
              Valeur indisponible
            </fbt>
          </p>
        )}
      </div>
      <div className="text-xs leading-relaxed text-text-secondary">
        {description !== undefined && <p className="m-0 text-text">{description.description}</p>}
        <p className="mt-2 mb-0">
          <fbt desc="Source of the metric shown on the home page">
            Source :{" "}
            <fbt:param name="source">
              {`${metric.source.attribution} · ${shortLicense(metric.source.license)}`}
            </fbt:param>
          </fbt>
        </p>
        <p className="m-0">
          <fbt desc="Attribution of the neighbourhood boundaries on the home page map">
            Limites : © les contributeurs d'OpenStreetMap
          </fbt>
        </p>
      </div>
    </div>
  );
}
