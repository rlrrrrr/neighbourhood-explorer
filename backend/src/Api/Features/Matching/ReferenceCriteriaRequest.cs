namespace NeighbourhoodExplorer.Api.Features.Matching;

public sealed record ReferenceCriteriaRequest(
    IReadOnlyList<MatchPreference> ExplicitPreferences,
    IReadOnlyDictionary<string, double> ReferenceValues,
    IReadOnlyDictionary<string, ReferenceAdjustment> Adjustments);
