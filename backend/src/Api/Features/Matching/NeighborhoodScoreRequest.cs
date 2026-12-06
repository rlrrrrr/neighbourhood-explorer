namespace NeighbourhoodExplorer.Api.Features.Matching;

public sealed record NeighborhoodScoreRequest(
    IReadOnlyList<MatchPreference> Preferences,
    IReadOnlyList<NeighborhoodMetricValues> Neighborhoods,
    int Limit,
    long? ReferenceNeighborhoodId = null);
