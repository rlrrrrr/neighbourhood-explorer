import { apiRequest } from "../../api/api-client";
import {
  neighborhoodReviewsResponseSchema,
  reviewItemSchema,
  upsertReviewInputSchema,
  type NeighborhoodReviews,
  type ReviewItem,
  type UpsertReviewInput,
} from "./review-schemas";

export async function listNeighborhoodReviews(
  neighborhoodId: number,
): Promise<NeighborhoodReviews> {
  const payload = await apiRequest({
    path: `/api/v1/neighborhoods/${neighborhoodId}/reviews`,
  });

  return neighborhoodReviewsResponseSchema.parse(payload);
}

export async function upsertNeighborhoodReview({
  neighborhoodId,
  input,
}: {
  neighborhoodId: number;
  input: UpsertReviewInput;
}): Promise<ReviewItem> {
  const parsed = upsertReviewInputSchema.parse(input);

  const payload = await apiRequest({
    path: `/api/v1/neighborhoods/${neighborhoodId}/reviews`,
    method: "PUT",
    body: parsed,
    csrf: true,
  });

  return reviewItemSchema.parse(payload);
}

export async function deleteNeighborhoodReview({
  neighborhoodId,
  reviewId,
  asAdmin = false,
}: {
  neighborhoodId: number;
  reviewId: number;
  asAdmin?: boolean;
}): Promise<void> {
  const path = asAdmin
    ? `/api/v1/admin/reviews/${reviewId}`
    : `/api/v1/neighborhoods/${neighborhoodId}/reviews/${reviewId}`;

  await apiRequest({
    path,
    method: "DELETE",
    csrf: true,
  });
}
