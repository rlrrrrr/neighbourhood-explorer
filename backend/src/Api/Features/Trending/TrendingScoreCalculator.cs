namespace NeighbourhoodExplorer.Api.Features.Trending;

public sealed record TrendingCandidate(
    long NeighborhoodId,
    string Name,
    string DistrictName,
    int ReviewCount,
    int RatingSum,
    DateTimeOffset LatestReviewAt);

public sealed record RankedTrendingNeighborhood(
    long NeighborhoodId,
    string Name,
    string DistrictName,
    int ReviewCount,
    double AverageRating,
    double Score,
    DateTimeOffset LatestReviewAt);

public static class TrendingScoreCalculator
{
    public const string MethodVersion = "reviews-v1";
    private const double PriorWeight = 2.0;
    private const double PriorMean = 3.0;

    public static double ComputeScore(int reviewCount, int ratingSum)
    {
        if (reviewCount <= 0)
        {
            return 0;
        }

        var score = (ratingSum + (PriorWeight * PriorMean)) / (reviewCount + PriorWeight);
        return Math.Round(score, 2, MidpointRounding.AwayFromZero);
    }

    public static IReadOnlyList<RankedTrendingNeighborhood> Rank(
        IEnumerable<TrendingCandidate> candidates) =>
        candidates
            .Where(candidate => candidate.ReviewCount > 0)
            .Select(candidate => new RankedTrendingNeighborhood(
                candidate.NeighborhoodId,
                candidate.Name,
                candidate.DistrictName,
                candidate.ReviewCount,
                Math.Round(
                    (double)candidate.RatingSum / candidate.ReviewCount,
                    2,
                    MidpointRounding.AwayFromZero),
                ComputeScore(candidate.ReviewCount, candidate.RatingSum),
                candidate.LatestReviewAt))
            .OrderByDescending(item => item.Score)
            .ThenByDescending(item => item.ReviewCount)
            .ThenByDescending(item => item.AverageRating)
            .ThenBy(item => item.NeighborhoodId)
            .ToList();
}
