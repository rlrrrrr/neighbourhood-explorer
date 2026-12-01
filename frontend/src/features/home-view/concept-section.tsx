import { lazy, Suspense, useState } from "react";
import { CatchBoundary } from "@tanstack/react-router";
import { fbs, useLocaleContext } from "fbtee";
import { Button } from "../../components/ui/button";
import type { ChoroplethProperties } from "../map-view/choropleth";
import { DEFAULT_METRIC_KEY } from "../metrics/default-metric";
import { localizedMetricName } from "../metrics/metric-presentation";
import { pickConceptMetrics } from "./concept-metrics";
import { ConceptPanel } from "./concept-panel";
import { formatNeighborhoodValue } from "./concept-value";
import { SectionHeading } from "./section-heading";
import { useHomeMapData } from "./use-home-map-data";
import { WithoutMap } from "./without-map";

const ConceptMap = lazy(() =>
  import("./concept-map").then((module) => ({ default: module.ConceptMap })),
);

export function ConceptSection({
  onOpenMap,
  onOpenNeighborhood,
}: {
  onOpenMap: () => void;
  onOpenNeighborhood: (neighborhoodId: number) => void;
}) {
  const { locale } = useLocaleContext();
  const [metricKey, setMetricKey] = useState(DEFAULT_METRIC_KEY);
  const [selectedId, setSelectedId] = useState<number | null>(null);
  const { state, reload } = useHomeMapData(metricKey);
  const data = state.status === "ready" ? state.data : null;

  const selected =
    data?.collection.features.find((feature) => feature.properties.id === selectedId)?.properties ??
    null;

  function describeHover(properties: ChoroplethProperties) {
    const place = `${properties.name} · ${properties.districtName}`;

    return data === null
      ? place
      : `${place} — ${formatNeighborhoodValue({ properties, metric: data.metric, locale })}`;
  }

  return (
    <section className="relative isolate overflow-clip pt-20 lg:pt-28">
      <div className="mx-auto w-full max-w-6xl px-4 sm:px-8">
        <div className="grid gap-6 lg:grid-cols-2 lg:items-end lg:gap-12">
          <SectionHeading
            label={<fbt desc="Label above the map section of the home page">La carte</fbt>}
            title={
              <fbt desc="Title of the map section of the home page">
                La ville, quartier par quartier.
              </fbt>
            }
          />
          <p className="m-0 text-lg text-text-secondary">
            <fbt desc="Explanation of metrics on the home page">
              Choisis une métrique : chaque quartier prend la teinte de sa valeur. Pas de note
              globale, chaque mesure garde son unité et sa source.
            </fbt>
          </p>
        </div>

        {data !== null && (
          <div
            role="group"
            aria-label={fbs("Métrique affichée", "Accessibility label of the metric choice")}
            className="mt-10 flex flex-wrap gap-2"
          >
            {pickConceptMetrics(data.metrics, DEFAULT_METRIC_KEY).map((metric) => {
              const isSelected = metric.key === data.metric.key;

              return (
                <Button
                  key={metric.key}
                  variant={isSelected ? "primary" : "outline"}
                  aria-pressed={isSelected}
                  onClick={() => setMetricKey(metric.key)}
                >
                  {localizedMetricName(metric, locale)}
                </Button>
              );
            })}
          </div>
        )}
      </div>

      <div className="relative mt-6">
        <div className="home-concept-map relative h-[24rem] w-full sm:h-[32rem] lg:h-[clamp(38rem,80svh,46rem)]">
          {data !== null ? (
            <CatchBoundary getResetKey={() => "home-concept-map"} errorComponent={WithoutMap}>
              <Suspense fallback={<div className="skeleton h-full w-full" />}>
                <ConceptMap
                  collection={data.collection}
                  metricKey={data.metric.key}
                  selectedNeighborhoodId={selectedId}
                  onSelectNeighborhood={setSelectedId}
                  describeHover={describeHover}
                />
              </Suspense>
            </CatchBoundary>
          ) : state.status === "loading" ? (
            <div className="skeleton h-full w-full" />
          ) : (
            <div
              role="status"
              className="flex h-full flex-col items-center justify-center gap-4 px-6 text-center"
            >
              <p className="m-0">
                <fbt desc="Shown when the home page map data cannot be loaded">
                  La carte des quartiers est indisponible pour le moment.
                </fbt>
              </p>
              <Button variant="outline" onClick={reload}>
                <fbt desc="Button reloading the home page map data">Réessayer</fbt>
              </Button>
            </div>
          )}
        </div>

        {data !== null && (
          <div className="pointer-events-none relative z-10 mx-auto -mt-8 w-full max-w-6xl px-4 sm:px-8 lg:absolute lg:inset-0 lg:mt-0 lg:flex lg:items-center">
            <div className="pointer-events-auto w-full lg:w-[21rem]">
              <ConceptPanel
                metric={data.metric}
                collection={data.collection}
                selected={selected}
                onClearSelection={() => setSelectedId(null)}
                onOpenNeighborhood={onOpenNeighborhood}
                onOpenMap={onOpenMap}
              />
            </div>
          </div>
        )}
      </div>
    </section>
  );
}
