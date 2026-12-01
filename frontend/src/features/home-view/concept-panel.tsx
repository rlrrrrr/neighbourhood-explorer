import { fbs, useLocaleContext } from "fbtee";
import { ArrowRight, X } from "lucide-react";
import { Button } from "../../components/ui/button";
import type { ChoroplethFeatureCollection, ChoroplethProperties } from "../map-view/choropleth";
import type { MetricDefinition } from "../metrics/metric-api-schema";
import { localizedMetricName, metricQualityLabel } from "../metrics/metric-presentation";
import { ConceptLegend } from "./concept-legend";
import { formatNeighborhoodValue } from "./concept-value";

/* La fiche posée sur la carte : le quartier choisi, puis la clé de lecture des teintes. */
export function ConceptPanel({
  metric,
  collection,
  selected,
  onClearSelection,
  onOpenNeighborhood,
  onOpenMap,
}: {
  metric: MetricDefinition;
  collection: ChoroplethFeatureCollection;
  selected: ChoroplethProperties | null;
  onClearSelection: () => void;
  onOpenNeighborhood: (neighborhoodId: number) => void;
  onOpenMap: () => void;
}) {
  const { locale } = useLocaleContext();

  return (
    <div className="flex flex-col gap-5 rounded-3xl bg-surface p-6 shadow-elevated">
      <div aria-live="polite">
        {selected === null ? (
          <>
            <h3 className="m-0 text-xl font-bold tracking-tight">
              {localizedMetricName(metric, locale)}
            </h3>
            <p className="mt-2 mb-0 text-sm text-text-secondary">
              <fbt desc="Hint above the home page map when no neighbourhood is selected">
                Choisis un quartier sur la carte pour lire sa valeur.
              </fbt>
            </p>
          </>
        ) : (
          <>
            <div className="flex items-start justify-between gap-3">
              <div>
                <h3 className="m-0 text-xl font-bold tracking-tight">{selected.name}</h3>
                <p className="m-0 text-sm text-text-secondary">{selected.districtName}</p>
              </div>
              <button
                type="button"
                onClick={onClearSelection}
                aria-label={fbs(
                  "Fermer la fiche du quartier",
                  "Button clearing the selected neighbourhood on the home page",
                )}
                className="-m-2 flex size-11 shrink-0 cursor-pointer items-center justify-center rounded-full hover:bg-bg focus-visible:outline-2 focus-visible:outline-action"
              >
                <X aria-hidden="true" className="size-4" />
              </button>
            </div>
            <p className="mt-4 mb-0 text-3xl font-bold tracking-tight tabular-nums">
              {formatNeighborhoodValue({ properties: selected, metric, locale })}
            </p>
            <p className="mt-1 mb-0 text-sm text-text-secondary">
              {localizedMetricName(metric, locale)}
              {selected.qualityFlag !== null && (
                <>
                  <span aria-hidden="true"> · </span>
                  {metricQualityLabel(selected.qualityFlag)}
                </>
              )}
            </p>
          </>
        )}
      </div>
      <div className="border-t border-border pt-5">
        <ConceptLegend metric={metric} collection={collection} />
      </div>
      <Button
        size="lg"
        className="w-full"
        onClick={() => (selected === null ? onOpenMap() : onOpenNeighborhood(selected.id))}
      >
        {selected === null ? (
          <fbt desc="Button opening the map view from the home page">Ouvrir la carte</fbt>
        ) : (
          <fbt desc="Button opening the selected neighbourhood in the map view">
            Voir la fiche sur la carte
          </fbt>
        )}
        <ArrowRight aria-hidden="true" className="size-4 rtl:-scale-x-100" />
      </Button>
    </div>
  );
}
