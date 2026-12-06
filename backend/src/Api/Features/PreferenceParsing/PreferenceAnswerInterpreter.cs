using NeighbourhoodExplorer.Api.Features.Matching;

namespace NeighbourhoodExplorer.Api.Features.PreferenceParsing;

public sealed record PreferenceInterpretationRequest(
    IReadOnlyDictionary<string, JudgmentAnswer> GateAnswers,
    IReadOnlyDictionary<string, JudgmentAnswer> ConceptAnswers,
    IReadOnlyDictionary<string, JudgmentAnswer> ExplicitAnswers,
    IReadOnlyDictionary<string, JudgmentAnswer> WishAnswers,
    IReadOnlyList<string> MetricKeys);

public sealed record PreferenceInterpretationResult(
    IReadOnlyList<MatchPreference> Preferences,
    IReadOnlyList<string> ApproximatedConcepts,
    IReadOnlyList<string> UncertainMetrics,
    IReadOnlyList<string> ConflictingMetrics,
    bool IsNeighborhoodRequest,
    bool MentionsReference,
    bool MentionsUnsupportedPrice);

public static class PreferenceAnswerInterpreter
{
    public const string HousingPriceMetricKey = "housing_price_per_m2";

    public static PreferenceInterpretationResult Interpret(
        PreferenceInterpretationRequest request)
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

            if (weight < PreferenceThresholds.MinimumExplicitWeight)
            {
                continue;
            }

            var chosen = hasExplicit ? explicitPreference! : derivedPreference!;
            merged.Add(new MatchPreference(
                metricKey,
                weight,
                chosen.Target,
                Source: hasExplicit ? explicitPreference!.Source : derivedPreference!.Source));
        }

        var preferences = merged
            .OrderByDescending(preference => preference.Weight)
            .ThenBy(preference => preference.MetricKey, StringComparer.Ordinal)
            .Take(PreferenceThresholds.MaxCriteria)
            .ToList();

        return new PreferenceInterpretationResult(
            preferences,
            ActiveConcepts(request.ConceptAnswers),
            UncertainMetrics(request),
            ConflictingMetrics(request.ConceptAnswers),
            IsNeighborhoodRequest(request.GateAnswers),
            MentionsReference(request.GateAnswers),
            MentionsUnsupportedPrice(request.GateAnswers)
                && !preferences.Any(preference => preference.MetricKey == HousingPriceMetricKey));
    }

    public static double GateProbability(
        IReadOnlyDictionary<string, JudgmentAnswer> answers,
        string questionId) =>
        answers.TryGetValue(questionId, out var answer) && answer is YesNoAnswer yesNo
            ? yesNo.Probability
            : 0;

    public static IReadOnlyList<string> ExplicitGateMetrics(
        IReadOnlyDictionary<string, JudgmentAnswer> answers,
        IReadOnlyList<string> metricKeys) =>
        metricKeys
            .Where(metricKey => ExplicitGateProbability(answers, metricKey)
                >= PreferenceThresholds.ExplicitGate)
            .ToList();

    public static double ExplicitGateProbability(
        IReadOnlyDictionary<string, JudgmentAnswer> answers,
        string metricKey)
    {
        if (!answers.TryGetValue($"explicit__{metricKey}", out var answer)
            || answer is not ScoreAnswer score)
        {
            return 0;
        }

        return ScoreAtLeast(score, 1);
    }

    public static string? ReadIntent(
        IReadOnlyDictionary<string, JudgmentAnswer> gateAnswers)
    {
        if (!gateAnswers.TryGetValue("intent", out var answer)
            || answer is not ChoiceAnswer choice)
        {
            return null;
        }

        return choice.Choice;
    }

    private static List<MatchPreference> ReadExplicitPreferences(
        PreferenceInterpretationRequest request)
    {
        var preferences = new List<MatchPreference>();

        foreach (var metricKey in request.MetricKeys)
        {
            if (ExplicitGateProbability(request.ExplicitAnswers, metricKey)
                < PreferenceThresholds.ExplicitGate)
            {
                continue;
            }

            var weight = ExplicitWeight(request.ExplicitAnswers, metricKey);
            if (weight < PreferenceThresholds.MinimumExplicitWeight)
            {
                continue;
            }

            if (!TryReadWish(request.WishAnswers, metricKey, out var wish)
                || wish.Probability < PreferenceThresholds.CertainWish)
            {
                continue;
            }

            var target = wish.Choice switch
            {
                "find" => MatchTarget.High,
                "avoid" => MatchTarget.Low,
                _ => MatchTarget.Any,
            };

            if (target == MatchTarget.Any)
            {
                continue;
            }

            preferences.Add(new MatchPreference(metricKey, weight, target, Source: "explicit"));
        }

        return preferences;
    }

    private static Dictionary<string, MatchPreference> ReadConceptPreferences(
        IReadOnlyDictionary<string, JudgmentAnswer> conceptAnswers)
    {
        var merged = new Dictionary<string, MatchPreference>(StringComparer.Ordinal);

        foreach (var concept in ConceptCatalog.All)
        {
            var activation = ConceptActivation(conceptAnswers, concept.Id);
            if (activation < PreferenceThresholds.ActiveConcept)
            {
                continue;
            }

            foreach (var effect in concept.Effects)
            {
                var weight = activation * effect.Coefficient;
                if (weight < PreferenceThresholds.MinimumExplicitWeight)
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
                    effect.Target,
                    Source: "concept");
            }
        }

        return merged;
    }

    private static IReadOnlyList<string> ActiveConcepts(
        IReadOnlyDictionary<string, JudgmentAnswer> conceptAnswers) =>
        ConceptCatalog.All
            .Where(concept =>
                ConceptActivation(conceptAnswers, concept.Id)
                >= PreferenceThresholds.ActiveConcept)
            .Select(concept => concept.Id)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToList();

    private static IReadOnlyList<string> UncertainMetrics(
        PreferenceInterpretationRequest request) =>
        request.MetricKeys
            .Where(metricKey =>
                ExplicitGateProbability(request.ExplicitAnswers, metricKey)
                    >= PreferenceThresholds.ExplicitGate
                && (!TryReadWish(request.WishAnswers, metricKey, out var wish)
                    || wish.Probability < PreferenceThresholds.CertainWish))
            .ToList();

    private static IReadOnlyList<string> ConflictingMetrics(
        IReadOnlyDictionary<string, JudgmentAnswer> conceptAnswers)
    {
        var targetsByMetric = new Dictionary<string, HashSet<MatchTarget>>(StringComparer.Ordinal);

        foreach (var concept in ConceptCatalog.All)
        {
            var activation = ConceptActivation(conceptAnswers, concept.Id);
            if (activation < PreferenceThresholds.ActiveConcept)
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
        > PreferenceThresholds.RejectRequestAt;

    private static bool MentionsReference(
        IReadOnlyDictionary<string, JudgmentAnswer> gateAnswers) =>
        GateProbability(gateAnswers, "gate__mentions_reference")
        >= PreferenceThresholds.ReferencePossible;

    private static bool MentionsUnsupportedPrice(
        IReadOnlyDictionary<string, JudgmentAnswer> gateAnswers) =>
        GateProbability(gateAnswers, "gate__mentions_unsupported_price")
        >= PreferenceThresholds.UnsupportedTopic;

    private static double ExplicitWeight(
        IReadOnlyDictionary<string, JudgmentAnswer> answers,
        string metricKey) =>
        answers.TryGetValue($"explicit__{metricKey}", out var answer) && answer is ScoreAnswer score
            ? Math.Clamp(ExpectedValue(score) / 3, 0, 1)
            : 0;

    private static double ConceptActivation(
        IReadOnlyDictionary<string, JudgmentAnswer> answers,
        string conceptId) =>
        answers.TryGetValue($"concept__{conceptId}", out var answer) && answer is ScoreAnswer score
            ? Math.Clamp(ExpectedValue(score) / 4, 0, 1)
            : 0;

    private static double ExpectedValue(ScoreAnswer score) =>
        score.Probabilities is { Count: > 0 } probabilities
            ? probabilities.Sum(entry => entry.Key * entry.Value)
            : score.Score;

    private static double ScoreAtLeast(ScoreAnswer score, int threshold)
    {
        if (score.Probabilities is { Count: > 0 } probabilities)
        {
            return Math.Clamp(
                probabilities
                    .Where(entry => entry.Key >= threshold)
                    .Sum(entry => entry.Value),
                0,
                1);
        }

        return score.Score >= threshold ? 1 : 0;
    }

    private static bool TryReadWish(
        IReadOnlyDictionary<string, JudgmentAnswer> answers,
        string metricKey,
        out ChoiceAnswer wish)
    {
        if (answers.TryGetValue($"wish__{metricKey}", out var answer)
            && answer is ChoiceAnswer choice)
        {
            wish = choice;
            return true;
        }

        wish = null!;
        return false;
    }
}
