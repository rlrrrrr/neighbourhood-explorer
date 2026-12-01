import { useQuery } from "@tanstack/react-query";
import { useLocaleContext } from "fbtee";
import { Map, Star } from "lucide-react";
import { Button } from "../../components/ui/button";
import { cn } from "../../components/ui/cn";
import { reviewQueryKeys } from "../reviews/review-queries";
import { listTrendingNeighborhoods } from "./trending-client";
import type { TrendingNeighborhood } from "./trending-schemas";

interface TrendingPageProps {
  onShowOnMap: (neighborhoodId: number) => void;
}

function formatDate(isoDate: string, locale: string): string {
  const parsed = new Date(isoDate);

  if (Number.isNaN(parsed.getTime())) {
    return isoDate;
  }

  return new Intl.DateTimeFormat(locale, {
    year: "numeric",
    month: "short",
    day: "numeric",
  }).format(parsed);
}

function TrendingRow({
  item,
  rank,
  locale,
  onShowOnMap,
}: {
  item: TrendingNeighborhood;
  rank: number;
  locale: string;
  onShowOnMap: (neighborhoodId: number) => void;
}) {
  return (
    <li className="flex flex-wrap items-center justify-between gap-4 rounded-2xl border border-border bg-surface p-4 shadow-elevated transition-shadow hover:shadow-elevated-hover">
      <div className="flex min-w-0 items-center gap-3">
        <span
          className={cn(
            "inline-flex size-8 shrink-0 items-center justify-center rounded-full text-xs font-bold tabular-nums",
            rank <= 3 ? "bg-action text-action-text" : "bg-bg text-text-secondary",
          )}
        >
          #{rank}
        </span>
        <div className="min-w-0">
          <button
            type="button"
            onClick={() => onShowOnMap(item.neighborhoodId)}
            className="cursor-pointer truncate text-start text-sm font-semibold text-text hover:text-action focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-action"
          >
            {item.name}
          </button>
          <p className="text-xs text-text-secondary">
            {item.districtName} ·{" "}
            <fbt desc="Latest review date on trending card">
              Dernier avis le{" "}
              <fbt:param name="date">{formatDate(item.latestReviewAt, locale)}</fbt:param>
            </fbt>
          </p>
        </div>
      </div>

      <div className="flex items-center gap-4">
        <div className="text-end">
          <div className="flex items-center justify-end gap-1 text-sm font-semibold tabular-nums text-text">
            <Star aria-hidden="true" className="size-4 fill-current text-action" />
            <span>{item.averageRating.toFixed(1)}</span>
            <span className="text-xs font-normal text-text-secondary">({item.reviewCount})</span>
          </div>
          <p className="text-[11px] tabular-nums text-text-secondary">
            <fbt desc="Trending score label">
              Score : <fbt:param name="score">{item.score.toFixed(2)}</fbt:param>
            </fbt>
          </p>
        </div>

        <Button size="sm" variant="outline" onClick={() => onShowOnMap(item.neighborhoodId)}>
          <Map aria-hidden="true" className="size-4" />
          <fbt desc="Button opening the neighborhood on the map from trending">
            Voir sur la carte
          </fbt>
        </Button>
      </div>
    </li>
  );
}

export function TrendingPage({ onShowOnMap }: TrendingPageProps) {
  const { locale } = useLocaleContext();

  const trendingQuery = useQuery({
    queryKey: reviewQueryKeys.trending,
    queryFn: () => listTrendingNeighborhoods(50),
  });

  return (
    <div className="mx-auto w-full max-w-4xl flex-1 px-4 py-8 sm:px-8">
      <h1 className="text-2xl font-semibold tracking-tight text-balance">
        <fbt desc="Title of the trending page">Quartiers tendances</fbt>
      </h1>
      <p className="mt-1.5 max-w-2xl text-sm text-text-secondary">
        <fbt desc="Subtitle of the trending page explaining that ranking is based on community reviews">
          Classement des quartiers selon les avis publiés par la communauté. Les quartiers les mieux
          notés montent en tête.
        </fbt>
      </p>

      {trendingQuery.isPending ? (
        <p role="status" className="mt-8 text-sm text-text-secondary">
          <fbt desc="Loading message on the trending page">Chargement des tendances…</fbt>
        </p>
      ) : null}

      {trendingQuery.isError ? (
        <div role="alert" className="mt-8 rounded-2xl bg-surface p-6 shadow-elevated">
          <p className="text-sm font-semibold">
            <fbt desc="Error message when trending neighborhoods fail to load">
              Impossible de charger les tendances.
            </fbt>
          </p>
          <Button
            size="sm"
            variant="outline"
            className="mt-4"
            onClick={() => void trendingQuery.refetch()}
          >
            <fbt desc="Retry loading trending neighborhoods">Réessayer</fbt>
          </Button>
        </div>
      ) : null}

      {trendingQuery.data && trendingQuery.data.items.length === 0 ? (
        <div className="mt-8 rounded-2xl bg-surface p-6 shadow-elevated">
          <p className="text-sm text-text-secondary">
            <fbt desc="Empty state on trending page when no neighborhood has reviews yet">
              Aucun quartier n'a encore reçu d'avis. Ouvre la carte ou les données pour laisser le
              premier avis.
            </fbt>
          </p>
        </div>
      ) : null}

      {trendingQuery.data && trendingQuery.data.items.length > 0 ? (
        <ol className="mt-6 space-y-3">
          {trendingQuery.data.items.map((item, index) => (
            <TrendingRow
              key={item.neighborhoodId}
              item={item}
              rank={index + 1}
              locale={locale}
              onShowOnMap={onShowOnMap}
            />
          ))}
        </ol>
      ) : null}
    </div>
  );
}
