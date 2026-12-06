namespace NeighbourhoodExplorer.Api.Features.Reviews;

public sealed class Review
{
    public long Id { get; init; }

    public required string UserId { get; init; }

    public required string TargetType { get; init; }

    public required string TargetId { get; init; }

    public int Rating { get; set; }

    public string[] Tags { get; set; } = [];

    public required string Body { get; set; }

    public bool IsVisible { get; set; } = true;

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset UpdatedAt { get; set; }
}
