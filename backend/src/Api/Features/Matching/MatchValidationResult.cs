namespace NeighbourhoodExplorer.Api.Features.Matching;

public sealed record MatchValidationResult(
    MatchCriteria? Criteria,
    string? ErrorCode,
    string? ErrorDetail)
{
    public bool IsValid => Criteria is not null;

    public static MatchValidationResult Valid(MatchCriteria criteria) =>
        new(criteria, null, null);

    public static MatchValidationResult Invalid(string code, string detail) =>
        new(null, code, detail);
}
