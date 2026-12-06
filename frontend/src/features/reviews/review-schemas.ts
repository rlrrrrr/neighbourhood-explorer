import * as z from "zod";
import type { components } from "../../generated/api";

export const reviewItemSchema = z.object({
  id: z.number().int().positive(),
  targetId: z.string().min(1),
  authorDisplayName: z.string().min(1),
  rating: z.number().int().min(1).max(5),
  tags: z.array(z.string()),
  body: z.string().min(1).max(280),
  createdAt: z.string(),
  updatedAt: z.string(),
  isMine: z.boolean(),
}) satisfies z.ZodType<components["schemas"]["ReviewResponse"]>;

export const neighborhoodReviewsResponseSchema = z.object({
  targetId: z.string().min(1),
  totalCount: z.number().int().nonnegative(),
  averageRating: z.number().nullable(),
  reviews: z.array(reviewItemSchema),
}) satisfies z.ZodType<components["schemas"]["NeighborhoodReviewsResponse"]>;

export const upsertReviewInputSchema = z.object({
  rating: z.number().int().min(1).max(5),
  tags: z.array(z.string().trim().min(1).max(64)).max(3).optional(),
  body: z.string().trim().min(1).max(280),
});

export type ReviewItem = z.infer<typeof reviewItemSchema>;

export type NeighborhoodReviews = z.infer<typeof neighborhoodReviewsResponseSchema>;

export type UpsertReviewInput = z.infer<typeof upsertReviewInputSchema>;
