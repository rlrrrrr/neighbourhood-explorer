namespace NeighbourhoodExplorer.Api.Features.Matching;

public sealed record NeighborhoodScoreResult(
    long NeighborhoodId,
    double Score,
    double Coverage,
    bool IsPartial,
    IReadOnlyList<MatchContribution> Contributions,
    IReadOnlyList<string> Strengths,
    IReadOnlyList<string> Weaknesses);
