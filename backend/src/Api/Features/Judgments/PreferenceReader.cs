using NeighbourhoodExplorer.Api.Features.Matching;

namespace NeighbourhoodExplorer.Api.Features.Judgments;

public sealed record PreferenceReadRequest(
    IReadOnlyDictionary<string, JudgmentAnswer> GateAnswers,
    IReadOnlyDictionary<string, JudgmentAnswer> ConceptAnswers,
    IReadOnlyDictionary<string, JudgmentAnswer> ImportanceAnswers,
    IReadOnlyDictionary<string, JudgmentAnswer> DirectionAnswers,
    IReadOnlyDictionary<string, string> Polarities,
    IReadOnlyList<string> MetricKeys);

public sealed record PreferenceReadResult(
    IReadOnlyList<MatchPreference> Preferences,
    IReadOnlyList<string> ApproximatedConcepts,
    IReadOnlyList<string> UncertainMetrics,
    IReadOnlyList<string> ConflictingMetrics,
    bool IsNeighborhoodRequest,
    bool MentionsReference,
    bool MentionsUnsupportedPrice);

public static class PreferenceReader
{
    public static PreferenceReadResult Read(PreferenceReadRequest request)
    {
        var explicitPreferences = ReadExplicitPreferences(request)
            .ToDictionary(preference => preference.MetricKey, StringComparer.Ordinal);
        var derivedPreferences = ReadConceptPreferences(request.ConceptAnswers);

        var merged = new List<MatchPreference>();
        foreach (var metricKey in explicitPreferences.Keys.Union(derivedPreferences.Keys))
        {
            var hasExplicit = explicitPreferences.TryGetValue(metricKey, out var explicitPreference);
            var hasDerived = derivedPreferences.TryGetValue(metricKey, out var derivedPreference);
            var weight = Math.Max(
                hasExplicit ? explicitPreference!.Weight : 0,
                hasDerived ? derivedPreference!.Weight : 0);

            if (weight < JudgmentThresholds.MinimumImportance)
            {
                continue;
            }

            merged.Add(new MatchPreference(
                metricKey,
                weight,
                hasExplicit ? explicitPreference!.Target : derivedPreference!.Target));
        }

        var preferences = merged
            .OrderByDescending(preference => preference.Weight)
            .ThenBy(preference => preference.MetricKey, StringComparer.Ordinal)
            .Take(JudgmentThresholds.MaxCriteria)
            .ToList();

        return new PreferenceReadResult(
            preferences,
            ActiveConcepts(request.ConceptAnswers),
            UncertainMetrics(request),
            ConflictingMetrics(request.ConceptAnswers),
            IsNeighborhoodRequest(request.GateAnswers),
            MentionsReference(request.GateAnswers),
            MentionsUnsupportedPrice(request.GateAnswers));
    }

    public static double GateProbability(
        IReadOnlyDictionary<string, JudgmentAnswer> answers,
        string questionId) =>
        answers.TryGetValue(questionId, out var answer) && answer is YesNoAnswer yesNo
            ? yesNo.Probability
            : 0;

    private static List<MatchPreference> ReadExplicitPreferences(PreferenceReadRequest request)
    {
        var preferences = new List<MatchPreference>();

        foreach (var metricKey in request.MetricKeys)
        {
            var weight = ImportanceWeight(request.ImportanceAnswers, $"importance__{metricKey}");
            if (weight < JudgmentThresholds.MinimumImportance)
            {
                continue;
            }

            if (!TryReadDirection(request.DirectionAnswers, metricKey, out var direction)
                || direction.Probability < JudgmentThresholds.CertainDirection)
            {
                continue;
            }

            if (direction.Choice == "any")
            {
                if (weight < JudgmentThresholds.DefaultPolarityMinimumWeight
                    || !TryDefaultTarget(request.Polarities, metricKey, out var fallback))
                {
                    continue;
                }

                preferences.Add(new MatchPreference(metricKey, weight, fallback));
                continue;
            }

            if (direction.Choice is "high" or "low")
            {
                preferences.Add(new MatchPreference(
                    metricKey,
                    weight,
                    direction.Choice == "high" ? MatchTarget.High : MatchTarget.Low));
            }
        }

        return preferences;
    }

    private static Dictionary<string, MatchPreference> ReadConceptPreferences(
        IReadOnlyDictionary<string, JudgmentAnswer> conceptAnswers)
    {
        var merged = new Dictionary<string, MatchPreference>(StringComparer.Ordinal);

        foreach (var concept in ConceptCatalog.All)
        {
            var activation = ImportanceWeight(conceptAnswers, $"concept__{concept.Id}");
            if (activation < JudgmentThresholds.ActiveConcept)
            {
                continue;
            }

            foreach (var effect in concept.Effects)
            {
                var weight = activation * effect.Coefficient;
                if (weight < JudgmentThresholds.MinimumImportance)
                {
                    continue;
                }

                if (merged.TryGetValue(effect.MetricKey, out var existing)
                    && existing.Weight >= weight)
                {
                    continue;
                }

                merged[effect.MetricKey] = new MatchPreference(
                    effect.MetricKey,
                    weight,
                    effect.Target);
            }
        }

        return merged;
    }

    private static IReadOnlyList<string> ActiveConcepts(
        IReadOnlyDictionary<string, JudgmentAnswer> conceptAnswers) =>
        ConceptCatalog.All
            .Where(concept =>
                ImportanceWeight(conceptAnswers, $"concept__{concept.Id}")
                >= JudgmentThresholds.ActiveConcept)
            .Select(concept => concept.Id)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToList();

    private static IReadOnlyList<string> UncertainMetrics(PreferenceReadRequest request)
    {
        var uncertain = new List<string>();

        foreach (var metricKey in request.MetricKeys)
        {
            var weight = ImportanceWeight(
                request.ImportanceAnswers,
                $"importance__{metricKey}");
            if (weight < JudgmentThresholds.DefaultPolarityMinimumWeight)
            {
                continue;
            }

            if (!TryReadDirection(request.DirectionAnswers, metricKey, out var direction)
                || direction.Probability < JudgmentThresholds.CertainDirection)
            {
                uncertain.Add(metricKey);
            }
        }

        return uncertain;
    }

    private static IReadOnlyList<string> ConflictingMetrics(
        IReadOnlyDictionary<string, JudgmentAnswer> conceptAnswers)
    {
        var targetsByMetric = new Dictionary<string, HashSet<MatchTarget>>(StringComparer.Ordinal);

        foreach (var concept in ConceptCatalog.All)
        {
            var activation = ImportanceWeight(conceptAnswers, $"concept__{concept.Id}");
            if (activation < JudgmentThresholds.ActiveConcept)
            {
                continue;
            }

            foreach (var effect in concept.Effects)
            {
                if (!targetsByMetric.TryGetValue(effect.MetricKey, out var targets))
                {
                    targets = [];
                    targetsByMetric[effect.MetricKey] = targets;
                }

                targets.Add(effect.Target);
            }
        }

        return targetsByMetric
            .Where(entry => entry.Value.Count > 1)
            .Select(entry => entry.Key)
            .OrderBy(metricKey => metricKey, StringComparer.Ordinal)
            .ToList();
    }

    private static bool IsNeighborhoodRequest(
        IReadOnlyDictionary<string, JudgmentAnswer> gateAnswers) =>
        GateProbability(gateAnswers, "gate__is_neighborhood_request")
        > JudgmentThresholds.RejectRequestAt;

    private static bool MentionsReference(
        IReadOnlyDictionary<string, JudgmentAnswer> gateAnswers) =>
        GateProbability(gateAnswers, "gate__mentions_reference")
        >= JudgmentThresholds.ReferencePossible;

    private static bool MentionsUnsupportedPrice(
        IReadOnlyDictionary<string, JudgmentAnswer> gateAnswers) =>
        GateProbability(gateAnswers, "gate__mentions_unsupported_price")
        >= JudgmentThresholds.UnsupportedTopic;

    private static double ImportanceWeight(
        IReadOnlyDictionary<string, JudgmentAnswer> answers,
        string questionId) =>
        answers.TryGetValue(questionId, out var answer) && answer is ScoreAnswer score
            ? Math.Clamp(score.Score / 4, 0, 1)
            : 0;

    private static bool TryReadDirection(
        IReadOnlyDictionary<string, JudgmentAnswer> answers,
        string metricKey,
        out ChoiceAnswer direction)
    {
        if (answers.TryGetValue($"direction__{metricKey}", out var answer)
            && answer is ChoiceAnswer choice)
        {
            direction = choice;
            return true;
        }

        direction = null!;
        return false;
    }

    private static bool TryDefaultTarget(
        IReadOnlyDictionary<string, string> polarities,
        string metricKey,
        out MatchTarget target)
    {
        switch (polarities.GetValueOrDefault(metricKey))
        {
            case "higher_is_better":
                target = MatchTarget.High;
                return true;
            case "lower_is_better":
                target = MatchTarget.Low;
                return true;
            default:
                target = MatchTarget.Any;
                return false;
        }
    }
}
