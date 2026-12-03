namespace NeighbourhoodExplorer.Api.Features.Matching;

public sealed record NeighborhoodMetricValues(
    long NeighborhoodId,
    IReadOnlyDictionary<string, double> NormalizedValues);
