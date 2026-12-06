import { fbs, fbt, useLocaleContext } from "fbtee";
import { useScrollOverflowHint } from "../../components/ui/scroll-affordance";
import type { Criteria } from "../criteria/criteria";
import type { MetricDefinition } from "../metrics/metric-api-schema";
import { localizedMetricName } from "../metrics/metric-presentation";
import { NeighborhoodReviewsContent } from "./neighborhood-reviews-content";

interface MapReviewsPanelProps {
  open: boolean;
  onClose: () => void;
  selectedNeighborhood: {
    id: number;
    name: string;
    districtName: string;
  } | null;
  metricName: string;
  criteria: Criteria;
  metrics: readonly MetricDefinition[];
}

export function MapReviewsPanel({
  open,
  onClose,
  selectedNeighborhood,
  metricName,
  criteria,
  metrics,
}: MapReviewsPanelProps) {
  const { containerRef, hasMore } = useScrollOverflowHint({ axis: "vertical" });
  const { locale } = useLocaleContext();

  const title = fbt("Avis", "Title of the reviews panel on the map");
  const closeLabel = fbs("Fermer le panneau des avis", "Close button of the reviews panel");

  const metricNames = new Map(
    metrics.map((metric) => [metric.key, localizedMetricName(metric, locale)]),
  );

  return (
    <div className="pointer-events-none absolute inset-0 flex flex-col items-end px-4 pb-52 pt-16 md:pb-16">
      <aside
        data-open={open ? "" : undefined}
        inert={!open}
        className="anchored-panel anchored-panel-origin-start material-panel grain pointer-events-auto flex max-h-full w-80 flex-col overflow-clip rounded-2xl shadow-elevated"
        aria-label={title}
      >
        <div className="flex items-center justify-between gap-2 border-b border-border px-4 py-3">
          <h2 className="text-sm font-bold">{title}</h2>
          <button
            type="button"
            aria-label={closeLabel}
            onClick={onClose}
            className="flex size-11 shrink-0 cursor-pointer items-center justify-center rounded-full text-text-secondary transition-colors duration-150 ease-out hover:bg-surface hover:text-text focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-action sm:size-8"
          >
            <svg
              viewBox="0 0 16 16"
              className="size-4"
              aria-hidden="true"
              fill="none"
              stroke="currentColor"
              strokeWidth="1.5"
              strokeLinecap="round"
            >
              <path d="M4 4l8 8M12 4l-8 8" />
            </svg>
          </button>
        </div>

        <div className="relative min-h-0 flex-1">
          <div ref={containerRef} className="h-full overflow-y-auto px-4 pb-8 pt-4">
            {open && selectedNeighborhood !== null ? (
              <NeighborhoodReviewsContent
                neighborhoodId={selectedNeighborhood.id}
                neighborhoodName={selectedNeighborhood.name}
                districtName={selectedNeighborhood.districtName}
                lensContext={{
                  metricName: metricName || undefined,
                  criteria,
                  metricNames,
                }}
              />
            ) : (
              <p className="rounded-xl bg-surface p-3 text-xs text-text-secondary">
                <fbt desc="Hint shown in the map reviews panel when no neighborhood is selected">
                  Sélectionne un quartier sur la carte ou dans la liste pour lire et publier des
                  avis.
                </fbt>
              </p>
            )}
          </div>

          {hasMore && (
            <div
              aria-hidden="true"
              className="pointer-events-none absolute inset-x-0 bottom-0 h-10 rounded-b-2xl bg-gradient-to-t from-panel-bg to-transparent"
            />
          )}
        </div>
      </aside>
    </div>
  );
}
