namespace NeighbourhoodExplorer.Api.Features.Trending.Contracts;

public sealed record TrendingNeighborhoodResponse(
    long NeighborhoodId,
    string Name,
    string DistrictName,
    int ReviewCount,
    double AverageRating,
    double Score,
    DateTimeOffset LatestReviewAt);
