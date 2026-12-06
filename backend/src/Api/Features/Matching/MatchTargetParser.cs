namespace NeighbourhoodExplorer.Api.Features.Matching;

public static class MatchTargetParser
{
    public static bool TryParse(string? value, out MatchTarget target)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "high":
                target = MatchTarget.High;
                return true;
            case "low":
                target = MatchTarget.Low;
                return true;
            case "any":
                target = MatchTarget.Any;
                return true;
            default:
                target = default;
                return false;
        }
    }
}
