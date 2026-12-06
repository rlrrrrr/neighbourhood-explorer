namespace NeighbourhoodExplorer.Api.Features.PreferenceParsing;

public interface IJudgmentModel
{
    Task<IReadOnlyDictionary<string, JudgmentAnswer>> JudgeAsync(
        JudgmentRequest request,
        CancellationToken cancellationToken);
}

public sealed class JudgmentModelException(string code, string detail) : Exception(detail)
{
    public string Code { get; } = code;
}
