namespace NeighbourhoodExplorer.Api.Features.Matching;

public sealed record MatchCriteria(
    IReadOnlyList<MatchPreference> Preferences,
    int Limit,
    MatchReferenceCriteria? Reference);
