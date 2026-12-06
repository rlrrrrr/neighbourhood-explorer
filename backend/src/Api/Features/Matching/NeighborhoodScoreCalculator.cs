namespace NeighbourhoodExplorer.Api.Features.Matching;

public static class NeighborhoodScoreCalculator
{
    public const string MethodVersion = "match-v1";

    public const string HousingPriceMetricKey = "housing_price_per_m2";

    public const double MinimumCoverage = 0.6;

    private const int MaxSignalCount = 2;

    private const double SignalThreshold = 0.5;

    public static MatchRanking ScoreNeighborhoods(NeighborhoodScoreRequest request)
    {
        var preferences = request.Preferences
            .Where(preference => preference.Target != MatchTarget.Any && preference.Weight > 0)
            .OrderBy(preference => preference.MetricKey, StringComparer.Ordinal)
            .ToList();
        var totalWeight = preferences.Sum(preference => preference.Weight);

        if (totalWeight <= 0 || request.Limit <= 0)
        {
            return new MatchRanking([], MethodVersion);
        }

        var results = request.Neighborhoods
            .Where(neighborhood =>
                request.ReferenceNeighborhoodId is not { } referenceId
                || neighborhood.NeighborhoodId != referenceId)
            .Select(neighborhood => ScoreNeighborhood(neighborhood, preferences, totalWeight))
            .ToList();
        results.Sort(CompareResults);

        var filterPartial = preferences.Any(preference =>
            preference.MetricKey == HousingPriceMetricKey
            && preference.Target != MatchTarget.Any
            && preference.Weight > 0);
        var filtered = filterPartial
            ? results.Where(result => !result.IsPartial).ToList()
            : results;

        return new MatchRanking(filtered.Take(request.Limit).ToList(), MethodVersion);
    }

    private static NeighborhoodScoreResult ScoreNeighborhood(
        NeighborhoodMetricValues neighborhood,
        IReadOnlyList<MatchPreference> preferences,
        double totalWeight)
    {
        var available = new List<ScoredCriterion>();
        var availableWeight = 0d;

        foreach (var preference in preferences)
        {
            if (!neighborhood.NormalizedValues.TryGetValue(preference.MetricKey, out var rawNormalized))
            {
                continue;
            }

            if (!double.IsFinite(rawNormalized))
            {
                continue;
            }

            var normalized = Math.Clamp(rawNormalized, 0, 1);
            if (!TryComputeSatisfaction(preference, normalized, out var satisfaction))
            {
                continue;
            }

            available.Add(new ScoredCriterion(preference, normalized, satisfaction));
            availableWeight += preference.Weight;
        }

        if (availableWeight <= 0)
        {
            return new NeighborhoodScoreResult(
                neighborhood.NeighborhoodId,
                Score: 0,
                Coverage: 0,
                IsPartial: true,
                Contributions: [],
                Strengths: [],
                Weaknesses: []);
        }

        var contributions = new List<MatchContribution>(available.Count);
        var score = 0d;

        foreach (var criterion in available)
        {
            var contribution = criterion.Preference.Weight / availableWeight * criterion.Satisfaction;
            contributions.Add(new MatchContribution(
                criterion.Preference.MetricKey,
                contribution,
                criterion.Normalized));
            score += contribution;
        }

        var coverage = Math.Clamp(availableWeight / totalWeight, 0, 1);

        return new NeighborhoodScoreResult(
            neighborhood.NeighborhoodId,
            Math.Clamp(score, 0, 1),
            coverage,
            IsPartial: coverage < MinimumCoverage,
            contributions,
            Strengths: SelectSignals(available, strongest: true),
            Weaknesses: SelectSignals(available, strongest: false));
    }

    private static bool TryComputeSatisfaction(
        MatchPreference preference,
        double normalized,
        out double satisfaction)
    {
        switch (preference.Target)
        {
            case MatchTarget.High:
                satisfaction = normalized;
                return true;
            case MatchTarget.Low:
                satisfaction = 1 - normalized;
                return true;
            case MatchTarget.Reference
                when preference.ReferenceTarget is { } target && double.IsFinite(target):
                satisfaction = 1 - Math.Abs(normalized - Math.Clamp(target, 0, 1));
                return true;
            default:
                satisfaction = 0;
                return false;
        }
    }

    private static IReadOnlyList<string> SelectSignals(
        IReadOnlyList<ScoredCriterion> available,
        bool strongest)
    {
        var candidates = strongest
            ? available
                .Where(criterion => criterion.Satisfaction >= SignalThreshold)
                .OrderByDescending(criterion => criterion.Satisfaction)
            : available
                .Where(criterion => criterion.Satisfaction < SignalThreshold)
                .OrderBy(criterion => criterion.Satisfaction);

        return candidates
            .ThenBy(criterion => criterion.Preference.MetricKey, StringComparer.Ordinal)
            .Take(MaxSignalCount)
            .Select(criterion => criterion.Preference.MetricKey)
            .ToList();
    }

    private static int CompareResults(NeighborhoodScoreResult left, NeighborhoodScoreResult right)
    {
        var scoreComparison = right.Score.CompareTo(left.Score);
        if (scoreComparison != 0)
        {
            return scoreComparison;
        }

        var partialComparison = left.IsPartial.CompareTo(right.IsPartial);
        if (partialComparison != 0)
        {
            return partialComparison;
        }

        var coverageComparison = right.Coverage.CompareTo(left.Coverage);
        return coverageComparison != 0
            ? coverageComparison
            : left.NeighborhoodId.CompareTo(right.NeighborhoodId);
    }

    private sealed record ScoredCriterion(
        MatchPreference Preference,
        double Normalized,
        double Satisfaction);
}
