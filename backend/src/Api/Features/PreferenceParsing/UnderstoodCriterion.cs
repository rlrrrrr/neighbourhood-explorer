using NeighbourhoodExplorer.Api.Features.Matching;

namespace NeighbourhoodExplorer.Api.Features.PreferenceParsing;

public sealed record UnderstoodCriterion(string MetricKey, string Target)
{
    public static string WireTarget(MatchTarget target) => target switch
    {
        MatchTarget.High => "high",
        MatchTarget.Low => "low",
        MatchTarget.Reference => "reference",
        _ => "any",
    };
}
