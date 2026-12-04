namespace NeighbourhoodExplorer.Api.Features.Matching;

public sealed record MatchPreference(
    string MetricKey,
    double Weight,
    MatchTarget Target,
    double? ReferenceTarget = null,
    string Source = "explicit");
