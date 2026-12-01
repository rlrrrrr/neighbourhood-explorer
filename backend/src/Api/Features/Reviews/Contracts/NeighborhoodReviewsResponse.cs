namespace NeighbourhoodExplorer.Api.Features.Reviews.Contracts;

public sealed record NeighborhoodReviewsResponse(
    string TargetId,
    int TotalCount,
    double? AverageRating,
    IReadOnlyList<ReviewResponse> Reviews);
