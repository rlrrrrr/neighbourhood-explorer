namespace NeighbourhoodExplorer.Api.Features.Matching;

public static class ReferenceCriteriaBuilder
{
    public const double DefaultWeight = 0.3;

    public const double AdjustmentDelta = 0.25;

    public static IReadOnlyList<MatchPreference> Build(ReferenceCriteriaRequest request)
    {
        var explicitMetricKeys = request.ExplicitPreferences
            .Where(preference => preference.Target != MatchTarget.Any && preference.Weight > 0)
            .Select(preference => preference.MetricKey)
            .ToHashSet(StringComparer.Ordinal);

        return request.ReferenceValues
            .Where(entry => double.IsFinite(entry.Value) && !explicitMetricKeys.Contains(entry.Key))
            .OrderBy(entry => entry.Key, StringComparer.Ordinal)
            .Select(entry => new MatchPreference(
                entry.Key,
                DefaultWeight,
                MatchTarget.Reference,
                Math.Clamp(entry.Value + Shift(request.Adjustments, entry.Key), 0, 1),
                Source: "reference"))
            .ToList();
    }

    private static double Shift(
        IReadOnlyDictionary<string, ReferenceAdjustment> adjustments,
        string metricKey)
    {
        if (!adjustments.TryGetValue(metricKey, out var adjustment))
        {
            return 0;
        }

        return adjustment switch
        {
            ReferenceAdjustment.More => AdjustmentDelta,
            ReferenceAdjustment.Less => -AdjustmentDelta,
            _ => 0,
        };
    }
}
