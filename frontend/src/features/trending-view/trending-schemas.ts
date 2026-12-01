import * as z from "zod";
import type { components } from "../../generated/api";

export const trendingNeighborhoodSchema = z.object({
  neighborhoodId: z.number().int().positive(),
  name: z.string().min(1),
  districtName: z.string().min(1),
  reviewCount: z.number().int().nonnegative(),
  averageRating: z.number(),
  score: z.number(),
  latestReviewAt: z.string(),
}) satisfies z.ZodType<components["schemas"]["TrendingNeighborhoodResponse"]>;

export const trendingResponseSchema = z.object({
  items: z.array(trendingNeighborhoodSchema),
  methodVersion: z.string(),
}) satisfies z.ZodType<components["schemas"]["TrendingResponse"]>;

export type TrendingNeighborhood = z.infer<typeof trendingNeighborhoodSchema>;

export type TrendingResponse = z.infer<typeof trendingResponseSchema>;
