namespace NeighbourhoodExplorer.Api.Features.Matching;

public sealed record MatchReferenceCriteria(
    long NeighborhoodId,
    IReadOnlyDictionary<string, ReferenceAdjustment> Adjustments);
