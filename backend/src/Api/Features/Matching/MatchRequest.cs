namespace NeighbourhoodExplorer.Api.Features.Matching;

public sealed record MatchPreferenceRequest(string? MetricKey, double Weight, string? Target);

public sealed record MatchAdjustmentRequest(string? MetricKey, string? Adjustment);

public sealed record MatchReferenceRequest(
    long? NeighborhoodId,
    IReadOnlyList<MatchAdjustmentRequest?>? Adjustments);

public sealed record MatchRequest(
    int CityId,
    IReadOnlyList<MatchPreferenceRequest?>? Preferences,
    int? Limit,
    MatchReferenceRequest? Reference = null);
