namespace NeighbourhoodExplorer.Api.Features.Reviews.Contracts;

public sealed record ReviewResponse(
    long Id,
    string TargetId,
    string AuthorDisplayName,
    int Rating,
    IReadOnlyList<string> Tags,
    string Body,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    bool IsMine);
