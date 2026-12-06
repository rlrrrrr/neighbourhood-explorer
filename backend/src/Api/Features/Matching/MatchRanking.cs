namespace NeighbourhoodExplorer.Api.Features.Matching;

public sealed record MatchRanking(IReadOnlyList<NeighborhoodScoreResult> Results, string MethodVersion);
