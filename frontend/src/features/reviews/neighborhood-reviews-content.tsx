import { useState } from "react";
import { Link } from "@tanstack/react-router";
import { fbs, fbt, useLocaleContext } from "fbtee";
import { Star, Trash2 } from "lucide-react";
import { Button } from "../../components/ui/button";
import { cn } from "../../components/ui/cn";
import { useSession } from "../accounts/account-queries";
import type { Criteria } from "../criteria/criteria";
import {
  useDeleteReviewMutation,
  useNeighborhoodReviews,
  useUpsertReviewMutation,
} from "./review-queries";
import type { ReviewItem } from "./review-schemas";

interface LensContext {
  metricName?: string;
  criteria?: Criteria;
  metricNames?: ReadonlyMap<string, string>;
}

interface NeighborhoodReviewsContentProps {
  neighborhoodId: number;
  neighborhoodName: string;
  districtName?: string;
  lensContext?: LensContext;
}

function formatReviewDate(isoDate: string, locale: string): string {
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

function StarRatingDisplay({ rating }: { rating: number }) {
  return (
    <span className="inline-flex items-center gap-0.5 text-action" aria-hidden="true">
      {[1, 2, 3, 4, 5].map((value) => (
        <Star
          key={value}
          className={cn("size-3.5", value <= rating ? "fill-current" : "opacity-25")}
        />
      ))}
    </span>
  );
}

function ReviewCard({
  review,
  locale,
  canDelete,
  isDeleting,
  onDelete,
}: {
  review: ReviewItem;
  locale: string;
  canDelete: boolean;
  isDeleting: boolean;
  onDelete: () => void;
}) {
  const deleteLabel = fbs("Supprimer cet avis", "Accessible label for removing a review");

  return (
    <article className="rounded-xl border border-border bg-surface p-3">
      <div className="flex items-start justify-between gap-2">
        <div className="min-w-0">
          <div className="flex flex-wrap items-center gap-2">
            <span className="truncate text-xs font-semibold text-text">
              {review.authorDisplayName}
            </span>
            {review.isMine ? (
              <span className="rounded-full bg-highlight px-2 py-0.5 text-[10px] font-semibold text-highlight-text">
                <fbt desc="Badge shown on the current user's own review">Mon avis</fbt>
              </span>
            ) : null}
          </div>
          <div className="mt-1 flex items-center gap-2">
            <StarRatingDisplay rating={review.rating} />
            <span className="sr-only">
              <fbt desc="Screen reader rating text">
                Note <fbt:param name="rating">{review.rating}</fbt:param> sur 5
              </fbt>
            </span>
            <time dateTime={review.updatedAt} className="text-[11px] text-text-secondary">
              {formatReviewDate(review.updatedAt, locale)}
            </time>
          </div>
        </div>
        {canDelete ? (
          <button
            type="button"
            disabled={isDeleting}
            aria-label={deleteLabel}
            title={deleteLabel}
            onClick={onDelete}
            className="inline-flex size-8 shrink-0 cursor-pointer items-center justify-center rounded-md text-text-secondary transition-colors duration-150 ease-out hover:bg-bg hover:text-action focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-action disabled:opacity-50"
          >
            <Trash2 aria-hidden="true" className="size-4" />
          </button>
        ) : null}
      </div>
      {review.tags.length > 0 ? (
        <div className="mt-2 flex flex-wrap gap-1">
          {review.tags.map((tag) => (
            <span
              key={tag}
              className="rounded-full border border-border bg-bg px-2 py-0.5 text-[11px] text-text-secondary"
            >
              {tag}
            </span>
          ))}
        </div>
      ) : null}
      <p className="mt-2 text-xs leading-relaxed text-text">{review.body}</p>
    </article>
  );
}

export function NeighborhoodReviewsContent({
  neighborhoodId,
  neighborhoodName,
  districtName,
  lensContext,
}: NeighborhoodReviewsContentProps) {
  const { locale } = useLocaleContext();
  const sessionQuery = useSession();
  const reviewsQuery = useNeighborhoodReviews(neighborhoodId);
  const upsertMutation = useUpsertReviewMutation(neighborhoodId);
  const deleteMutation = useDeleteReviewMutation(neighborhoodId);

  const session = sessionQuery.data ?? null;
  const existingMine = reviewsQuery.data?.reviews.find((review) => review.isMine);

  const [rating, setRating] = useState<number>(5);
  const [body, setBody] = useState<string>("");
  const [selectedTags, setSelectedTags] = useState<string[]>([]);
  const [filterByLensCriteria, setFilterByLensCriteria] = useState(false);
  const [formInitializedFor, setFormInitializedFor] = useState<number | null>(null);
  const [submitError, setSubmitError] = useState<string | null>(null);

  if (existingMine && formInitializedFor !== existingMine.id) {
    setFormInitializedFor(existingMine.id);
    setRating(existingMine.rating);
    setBody(existingMine.body);
    setSelectedTags([...existingMine.tags]);
  }

  const activeCriteriaKeys = lensContext?.criteria?.weights.map((item) => item.metricKey) ?? [];

  const allReviews = reviewsQuery.data?.reviews ?? [];

  const visibleReviews =
    filterByLensCriteria && activeCriteriaKeys.length > 0
      ? allReviews.filter((review) => review.tags.some((tag) => activeCriteriaKeys.includes(tag)))
      : allReviews;

  function toggleTag(tag: string) {
    setSelectedTags((current) => {
      if (current.includes(tag)) {
        return current.filter((item) => item !== tag);
      }

      if (current.length >= 3) {
        return current;
      }

      return [...current, tag];
    });
  }

  async function handleSubmit(event: React.FormEvent) {
    event.preventDefault();
    setSubmitError(null);
    const trimmed = body.trim();

    if (trimmed.length === 0) {
      setSubmitError(
        fbt(
          "Écris un court commentaire avant d'envoyer.",
          "Validation message when review body is empty",
        ),
      );

      return;
    }

    try {
      await upsertMutation.mutateAsync({
        rating,
        tags: selectedTags,
        body: trimmed,
      });

      if (!existingMine) {
        setBody("");
        setSelectedTags([]);
      }
    } catch {
      setSubmitError(
        fbt(
          "Impossible d'enregistrer l'avis pour le moment.",
          "Error shown when saving a review fails",
        ),
      );
    }
  }

  return (
    <div className="space-y-4">
      <div className="rounded-xl bg-surface p-3">
        <div className="flex items-baseline justify-between gap-2">
          <div>
            <p className="text-sm font-semibold text-text">{neighborhoodName}</p>
            {districtName ? <p className="text-xs text-text-secondary">{districtName}</p> : null}
          </div>
          {reviewsQuery.data ? (
            <div className="text-end">
              <p className="text-sm font-semibold tabular-nums text-text">
                {reviewsQuery.data.averageRating !== null
                  ? `${reviewsQuery.data.averageRating.toFixed(1)} / 5`
                  : "—"}
              </p>
              <p className="text-[11px] text-text-secondary">
                <fbt desc="Count of reviews for an area">
                  <fbt:param name="count">{reviewsQuery.data.totalCount}</fbt:param> avis
                </fbt>
              </p>
            </div>
          ) : null}
        </div>

        {lensContext?.metricName || activeCriteriaKeys.length > 0 ? (
          <div className="mt-2.5 border-t border-border pt-2.5 text-xs">
            {lensContext?.metricName ? (
              <p className="text-text-secondary">
                <fbt desc="Label before the active lens metric in the reviews panel">
                  Métrique de la lentille :
                </fbt>{" "}
                <span className="font-semibold text-text">{lensContext.metricName}</span>
              </p>
            ) : null}
            {activeCriteriaKeys.length > 0 ? (
              <div className="mt-1.5 flex flex-wrap items-center gap-1.5">
                {activeCriteriaKeys.map((key) => (
                  <span
                    key={key}
                    className="rounded-full bg-highlight px-2 py-0.5 text-[11px] font-medium text-highlight-text"
                  >
                    {lensContext?.metricNames?.get(key) ?? key}
                  </span>
                ))}
                <button
                  type="button"
                  onClick={() => setFilterByLensCriteria((prev) => !prev)}
                  className={cn(
                    "cursor-pointer rounded-full border px-2 py-0.5 text-[11px] font-medium transition-colors",
                    filterByLensCriteria
                      ? "border-action bg-action text-action-text"
                      : "border-border bg-bg text-text-secondary hover:text-text",
                  )}
                >
                  <fbt desc="Toggle filtering reviews by active lens criteria">
                    Filtrer par critères
                  </fbt>
                </button>
              </div>
            ) : null}
          </div>
        ) : null}
      </div>

      {session ? (
        <form
          onSubmit={handleSubmit}
          className="space-y-2.5 rounded-xl border border-border bg-surface p-3"
        >
          <div className="flex items-center justify-between gap-2">
            <span className="text-xs font-semibold text-text">
              {existingMine ? (
                <fbt desc="Heading when editing user's existing review">Modifier ton avis</fbt>
              ) : (
                <fbt desc="Heading when posting a new review">Laisser un avis</fbt>
              )}
            </span>
            <div
              className="flex items-center gap-1"
              role="radiogroup"
              aria-label={fbs("Note sur 5", "Rating out of 5")}
            >
              {[1, 2, 3, 4, 5].map((value) => (
                <button
                  key={value}
                  type="button"
                  role="radio"
                  aria-checked={rating === value}
                  aria-label={`${value} / 5`}
                  onClick={() => setRating(value)}
                  className="cursor-pointer rounded p-0.5 text-action transition-transform hover:scale-110 focus-visible:outline-2 focus-visible:outline-action"
                >
                  <Star className={cn("size-4", value <= rating ? "fill-current" : "opacity-25")} />
                </button>
              ))}
            </div>
          </div>

          {activeCriteriaKeys.length > 0 ? (
            <div className="flex flex-wrap gap-1">
              {activeCriteriaKeys.map((key) => {
                const active = selectedTags.includes(key);

                return (
                  <button
                    key={key}
                    type="button"
                    onClick={() => toggleTag(key)}
                    className={cn(
                      "cursor-pointer rounded-full border px-2 py-0.5 text-[11px] transition-colors",
                      active
                        ? "border-action bg-action text-action-text"
                        : "border-border bg-bg text-text-secondary hover:text-text",
                    )}
                  >
                    {lensContext?.metricNames?.get(key) ?? key}
                  </button>
                );
              })}
            </div>
          ) : null}

          <textarea
            value={body}
            onChange={(event) => setBody(event.target.value)}
            maxLength={280}
            rows={3}
            placeholder={fbs(
              "Partage ton expérience sur ce quartier (280 car. max)…",
              "Placeholder for review textarea",
            )}
            className="w-full resize-none rounded-lg border border-border bg-bg p-2 text-xs text-text placeholder:text-text-secondary focus-visible:outline-2 focus-visible:outline-action"
          />

          <div className="flex items-center justify-between gap-2">
            <span className="text-[11px] tabular-nums text-text-secondary">
              {body.trim().length}/280
            </span>
            <Button type="submit" size="sm" variant="primary" disabled={upsertMutation.isPending}>
              {existingMine ? (
                <fbt desc="Submit button updating an existing review">Mettre à jour</fbt>
              ) : (
                <fbt desc="Submit button posting a new review">Publier</fbt>
              )}
            </Button>
          </div>
          {submitError ? (
            <p role="alert" className="text-xs text-action">
              {submitError}
            </p>
          ) : null}
        </form>
      ) : (
        <div className="rounded-xl bg-surface p-3 text-xs text-text-secondary">
          <fbt desc="Prompt for anonymous visitors to sign in before posting a review">
            Connecte-toi pour publier un avis sur ce quartier.
          </fbt>{" "}
          <Link to="/login" className="font-semibold text-action underline underline-offset-2">
            <fbt desc="Sign in link inside the reviews prompt">Se connecter</fbt>
          </Link>
        </div>
      )}

      {reviewsQuery.isPending ? (
        <p role="status" className="text-xs text-text-secondary">
          <fbt desc="Loading indicator while reviews load">Chargement des avis…</fbt>
        </p>
      ) : null}

      {reviewsQuery.isError ? (
        <div role="alert" className="rounded-xl bg-surface p-3 text-xs text-text-secondary">
          <p>
            <fbt desc="Error shown when reviews fail to load">
              Impossible de charger les avis pour le moment.
            </fbt>
          </p>
          <Button
            size="sm"
            variant="outline"
            className="mt-2"
            onClick={() => void reviewsQuery.refetch()}
          >
            <fbt desc="Retry loading reviews">Réessayer</fbt>
          </Button>
        </div>
      ) : null}

      {reviewsQuery.data && visibleReviews.length === 0 ? (
        <p className="rounded-xl bg-surface p-3 text-xs text-text-secondary">
          {filterByLensCriteria ? (
            <fbt desc="Empty state when no review matches active lens criteria">
              Aucun avis ne correspond aux critères de la lentille.
            </fbt>
          ) : (
            <fbt desc="Empty state when an area has no reviews yet">
              Aucun avis pour ce quartier pour l'instant.
            </fbt>
          )}
        </p>
      ) : null}

      {visibleReviews.length > 0 ? (
        <div className="space-y-2">
          {visibleReviews.map((review) => (
            <ReviewCard
              key={review.id}
              review={review}
              locale={locale}
              canDelete={Boolean(session?.isAdmin || review.isMine)}
              isDeleting={deleteMutation.isPending}
              onDelete={() =>
                deleteMutation.mutate({
                  reviewId: review.id,
                  asAdmin: Boolean(session?.isAdmin && !review.isMine),
                })
              }
            />
          ))}
        </div>
      ) : null}
    </div>
  );
}
