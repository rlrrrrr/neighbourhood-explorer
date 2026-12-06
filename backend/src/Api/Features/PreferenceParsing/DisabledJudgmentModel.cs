namespace NeighbourhoodExplorer.Api.Features.PreferenceParsing;

public sealed class DisabledJudgmentModel : IJudgmentModel
{
    public Task<IReadOnlyDictionary<string, JudgmentAnswer>> JudgeAsync(
        JudgmentRequest request,
        CancellationToken cancellationToken) =>
        throw new JudgmentModelException(
            "ai_disabled",
            "Le modèle de jugement est désactivé sur cette instance.");
}
