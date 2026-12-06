import { describe, expect, it } from "vite-plus/test";
import { neighborhoodReviewsResponseSchema, upsertReviewInputSchema } from "./review-schemas";

describe("review schemas", () => {
  it("parses a neighborhood reviews response", () => {
    const parsed = neighborhoodReviewsResponseSchema.parse({
      targetId: "42",
      totalCount: 1,
      averageRating: 5,
      reviews: [
        {
          id: 1,
          targetId: "42",
          authorDisplayName: "Ada",
          rating: 5,
          tags: ["quiet"],
          body: "Calm streets and good parks.",
          createdAt: "2026-12-01T10:00:00Z",
          updatedAt: "2026-12-01T10:00:00Z",
          isMine: false,
        },
      ],
    });

    expect(parsed.totalCount).toBe(1);
    expect(parsed.reviews[0]?.authorDisplayName).toBe("Ada");
  });

  it("rejects out-of-range ratings or empty bodies", () => {
    expect(upsertReviewInputSchema.safeParse({ rating: 6, body: "Great" }).success).toBe(false);
    expect(upsertReviewInputSchema.safeParse({ rating: 4, body: "   " }).success).toBe(false);
    expect(
      upsertReviewInputSchema.safeParse({
        rating: 4,
        tags: ["a", "b", "c", "d"],
        body: "Nice",
      }).success,
    ).toBe(false);
  });
});
