import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  deleteNeighborhoodReview,
  listNeighborhoodReviews,
  upsertNeighborhoodReview,
} from "./review-client";
import type { UpsertReviewInput } from "./review-schemas";

export const reviewQueryKeys = {
  neighborhood: (neighborhoodId: number) => ["reviews", "neighborhood", neighborhoodId] as const,
  trending: ["trending"] as const,
};

export function useNeighborhoodReviews(neighborhoodId: number | null) {
  return useQuery({
    queryKey:
      neighborhoodId === null ? ["reviews", "none"] : reviewQueryKeys.neighborhood(neighborhoodId),
    queryFn: () => {
      if (neighborhoodId === null) {
        throw new Error("neighborhoodId is required");
      }

      return listNeighborhoodReviews(neighborhoodId);
    },
    enabled: neighborhoodId !== null,
  });
}

export function useUpsertReviewMutation(neighborhoodId: number) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (input: UpsertReviewInput) => upsertNeighborhoodReview({ neighborhoodId, input }),
    onSuccess: async () => {
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: reviewQueryKeys.neighborhood(neighborhoodId) }),
        queryClient.invalidateQueries({ queryKey: reviewQueryKeys.trending }),
      ]);
    },
  });
}

export function useDeleteReviewMutation(neighborhoodId: number) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ reviewId, asAdmin }: { reviewId: number; asAdmin?: boolean }) =>
      deleteNeighborhoodReview({ neighborhoodId, reviewId, asAdmin }),
    onSuccess: async () => {
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: reviewQueryKeys.neighborhood(neighborhoodId) }),
        queryClient.invalidateQueries({ queryKey: reviewQueryKeys.trending }),
      ]);
    },
  });
}
