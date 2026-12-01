namespace NeighbourhoodExplorer.Api.Features.Reviews.Contracts;

public sealed record UpsertReviewRequest(
    int Rating,
    IReadOnlyList<string>? Tags,
    string? Body);
