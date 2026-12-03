namespace NeighbourhoodExplorer.Api.Features.Matching;

public sealed record MatchResponse(
    IReadOnlyList<MatchResultResponse> Results,
    string MethodVersion);

public sealed record MatchResultResponse(
    long NeighborhoodId,
    double Score,
    double Coverage,
    bool IsPartial,
    IReadOnlyList<MatchContributionResponse> Contributions,
    IReadOnlyList<string> Strengths,
    IReadOnlyList<string> Weaknesses);

public sealed record MatchContributionResponse(
    string MetricKey,
    double Contribution,
    double Normalized);
