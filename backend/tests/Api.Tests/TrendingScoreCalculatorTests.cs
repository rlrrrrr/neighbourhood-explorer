using NeighbourhoodExplorer.Api.Features.Trending;
using Xunit;

namespace NeighbourhoodExplorer.Api.Tests;

public sealed class TrendingScoreCalculatorTests
{
    [Fact]
    public void Higher_rated_areas_rank_above_lower_rated_areas()
    {
        var now = DateTimeOffset.UtcNow;
        var candidates = new[]
        {
            new TrendingCandidate(10, "Low", "District A", ReviewCount: 3, RatingSum: 6, now),
            new TrendingCandidate(20, "High", "District B", ReviewCount: 3, RatingSum: 15, now),
            new TrendingCandidate(30, "Mid", "District C", ReviewCount: 3, RatingSum: 9, now),
        };

        var ranked = TrendingScoreCalculator.Rank(candidates);

        Assert.Equal([20L, 30L, 10L], ranked.Select(item => item.NeighborhoodId).ToArray());
    }

    [Fact]
    public void More_five_star_reviews_rank_above_single_five_star_review()
    {
        var now = DateTimeOffset.UtcNow;
        var candidates = new[]
        {
            new TrendingCandidate(10, "OneReview", "District A", ReviewCount: 1, RatingSum: 5, now),
            new TrendingCandidate(20, "FiveReviews", "District B", ReviewCount: 5, RatingSum: 25, now),
        };

        var ranked = TrendingScoreCalculator.Rank(candidates);

        Assert.Equal([20L, 10L], ranked.Select(item => item.NeighborhoodId).ToArray());
        Assert.True(ranked[0].Score > ranked[1].Score);
    }

    [Fact]
    public void Zero_review_candidates_are_excluded()
    {
        var now = DateTimeOffset.UtcNow;
        var candidates = new[]
        {
            new TrendingCandidate(10, "None", "District A", ReviewCount: 0, RatingSum: 0, now),
        };

        var ranked = TrendingScoreCalculator.Rank(candidates);

        Assert.Empty(ranked);
    }
}
