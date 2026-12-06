using NeighbourhoodExplorer.Api.Features.Matching;
using NeighbourhoodExplorer.Api.Features.PreferenceParsing;

namespace NeighbourhoodExplorer.Api.Tests;

public sealed class PreferenceAnswerInterpreterTests
{
    [Fact]
    public void Reads_an_explicit_preference_with_its_weight_and_direction()
    {
        var read = Read(
            explicitAnswers: [Explicit("cafes_density", 0, 0, 1, 0)],
            wishAnswers: [Choice("wish__cafes_density", "find", 0.95)],
            metricKeys: ["cafes_density"]);

        var preference = Assert.Single(read.Preferences);
        Assert.Equal("cafes_density", preference.MetricKey);
        Assert.Equal(2d / 3, preference.Weight, precision: 6);
        Assert.Equal(MatchTarget.High, preference.Target);
        Assert.Equal("explicit", preference.Source);
    }

    [Fact]
    public void Uses_the_expected_value_of_the_explicit_distribution()
    {
        var read = Read(
            explicitAnswers: [Explicit("cafes_density", 0.03, 0.10, 0.75, 0.12)],
            wishAnswers: [Choice("wish__cafes_density", "find", 0.95)],
            metricKeys: ["cafes_density"]);

        var preference = Assert.Single(read.Preferences);
        Assert.Equal(1.96 / 3, preference.Weight, precision: 6);
    }

    [Fact]
    public void Keeps_a_metric_that_does_not_pass_the_explicit_gate_out_of_the_score()
    {
        var read = Read(
            explicitAnswers: [Explicit("cafes_density", 0.75, 0.20, 0.04, 0.01)],
            wishAnswers: [Choice("wish__cafes_density", "find", 0.95)],
            metricKeys: ["cafes_density"]);

        Assert.Empty(read.Preferences);
        Assert.Empty(read.UncertainMetrics);
    }

    [Fact]
    public void Drops_an_uncertain_wish_and_lists_it_for_clarification()
    {
        var read = Read(
            explicitAnswers: [Explicit("cafes_density", 0.03, 0.10, 0.75, 0.12)],
            wishAnswers: [Choice("wish__cafes_density", "find", 0.5)],
            metricKeys: ["cafes_density"]);

        Assert.Empty(read.Preferences);
        Assert.Equal(["cafes_density"], read.UncertainMetrics);
    }

    [Fact]
    public void Reads_housing_price_per_m2_as_a_scorable_preference()
    {
        var read = Read(
            explicitAnswers: [Explicit("housing_price_per_m2", 0, 0, 1, 0)],
            wishAnswers: [Choice("wish__housing_price_per_m2", "avoid", 0.95)],
            metricKeys: ["housing_price_per_m2"]);

        var preference = Assert.Single(read.Preferences);
        Assert.Equal("housing_price_per_m2", preference.MetricKey);
        Assert.Equal(MatchTarget.Low, preference.Target);
        Assert.Equal("explicit", preference.Source);
        Assert.False(read.MentionsUnsupportedPrice);
    }

    [Fact]
    public void Does_not_report_price_unsupported_when_housing_price_per_m2_is_scorable()
    {
        var read = PreferenceAnswerInterpreter.Interpret(new PreferenceInterpretationRequest(
            new Dictionary<string, JudgmentAnswer>(StringComparer.Ordinal)
            {
                ["gate__is_neighborhood_request"] = new YesNoAnswer("gate__is_neighborhood_request", 0.95),
                ["gate__mentions_reference"] = new YesNoAnswer("gate__mentions_reference", 0.1),
                ["gate__mentions_unsupported_price"] = new YesNoAnswer("gate__mentions_unsupported_price", 0.95),
            },
            Answers([]),
            Answers([Explicit("housing_price_per_m2", 0, 0, 1, 0)]),
            Answers([Choice("wish__housing_price_per_m2", "avoid", 0.95)]),
            ["housing_price_per_m2"]));

        Assert.NotEmpty(read.Preferences);
        Assert.False(read.MentionsUnsupportedPrice);
    }

    [Fact]
    public void Reports_price_unsupported_when_no_supported_price_metric_is_scorable()
    {
        var read = PreferenceAnswerInterpreter.Interpret(new PreferenceInterpretationRequest(
            new Dictionary<string, JudgmentAnswer>(StringComparer.Ordinal)
            {
                ["gate__is_neighborhood_request"] = new YesNoAnswer("gate__is_neighborhood_request", 0.95),
                ["gate__mentions_reference"] = new YesNoAnswer("gate__mentions_reference", 0.1),
                ["gate__mentions_unsupported_price"] = new YesNoAnswer("gate__mentions_unsupported_price", 0.95),
            },
            Answers([]),
            Answers([]),
            Answers([]),
            ["cafes_density"]));

        Assert.True(read.MentionsUnsupportedPrice);
    }

    [Fact]
    public void Reads_an_avoid_wish_as_a_low_target()
    {
        var read = Read(
            explicitAnswers: [Explicit("cafes_density", 0.03, 0.10, 0.75, 0.12)],
            wishAnswers: [Choice("wish__cafes_density", "avoid", 0.95)],
            metricKeys: ["cafes_density"]);

        var preference = Assert.Single(read.Preferences);
        Assert.Equal(MatchTarget.Low, preference.Target);
    }

    [Fact]
    public void Derives_preferences_from_an_active_concept()
    {
        var read = Read(
            conceptAnswers: [Score("concept__calm", 3.4)],
            metricKeys: ["population_density", "greenery", "restaurant_density"]);

        Assert.Equal(["calm"], read.ApproximatedConcepts);
        var population = Assert.Single(
            read.Preferences,
            preference => preference.MetricKey == "population_density");
        Assert.Equal(MatchTarget.Low, population.Target);
        Assert.Equal(0.425, population.Weight, precision: 6);
        Assert.Equal("concept", population.Source);
        Assert.DoesNotContain(
            read.Preferences,
            preference => preference.MetricKey == "restaurant_density");
    }

    [Fact]
    public void An_explicit_preference_overrides_the_concept_on_the_same_metric()
    {
        var read = Read(
            conceptAnswers: [Score("concept__calm", 3.4)],
            explicitAnswers: [Explicit("population_density", 0, 0, 0, 1)],
            wishAnswers: [Choice("wish__population_density", "find", 0.95)],
            metricKeys: ["population_density"]);

        var preference = Assert.Single(
            read.Preferences,
            candidate => candidate.MetricKey == "population_density");
        Assert.Equal(MatchTarget.High, preference.Target);
        Assert.Equal(1, preference.Weight, precision: 6);
        Assert.Equal("explicit", preference.Source);
    }

    [Fact]
    public void Reports_opposing_concepts_on_the_same_metric()
    {
        var read = Read(
            conceptAnswers: [Score("concept__calm", 3.4), Score("concept__lively", 3.4)],
            metricKeys: ["population_density", "greenery", "restaurant_density"]);

        Assert.Contains("restaurant_density", read.ConflictingMetrics);
    }

    [Fact]
    public void Caps_the_number_of_criteria_at_eight()
    {
        var metricKeys = new[]
        {
            "cafes_density", "greenery", "population_density", "restaurant_density",
            "culture", "nightlife", "walkability", "transport_accessibility",
            "education_accessibility", "healthcare_accessibility", "land_use_diversity",
        };

        var read = Read(
            explicitAnswers: metricKeys
                .Select(metricKey => Explicit(metricKey, 0, 0, 1, 0))
                .ToList(),
            wishAnswers: metricKeys
                .Select(metricKey => Choice($"wish__{metricKey}", "find", 0.95))
                .ToList(),
            metricKeys: metricKeys);

        Assert.Equal(8, read.Preferences.Count);
        Assert.Equal(
            read.Preferences
                .Select(preference => preference.MetricKey)
                .OrderBy(metricKey => metricKey, StringComparer.Ordinal),
            read.Preferences.Select(preference => preference.MetricKey));
    }

    private static PreferenceInterpretationResult Read(
        IReadOnlyList<JudgmentAnswer>? conceptAnswers = null,
        IReadOnlyList<JudgmentAnswer>? explicitAnswers = null,
        IReadOnlyList<JudgmentAnswer>? wishAnswers = null,
        IReadOnlyList<string>? metricKeys = null)
    {
        return PreferenceAnswerInterpreter.Interpret(new PreferenceInterpretationRequest(
            new Dictionary<string, JudgmentAnswer>(StringComparer.Ordinal)
            {
                ["gate__is_neighborhood_request"] = new YesNoAnswer(
                    "gate__is_neighborhood_request", 0.95),
                ["gate__mentions_reference"] = new YesNoAnswer(
                    "gate__mentions_reference", 0.1),
                ["gate__mentions_unsupported_price"] = new YesNoAnswer(
                    "gate__mentions_unsupported_price", 0.1),
            },
            Answers(conceptAnswers),
            Answers(explicitAnswers),
            Answers(wishAnswers),
            metricKeys ?? ["cafes_density"]));
    }

    private static IReadOnlyDictionary<string, JudgmentAnswer> Answers(
        IReadOnlyList<JudgmentAnswer>? answers) =>
        (answers ?? [])
            .ToDictionary(answer => answer.QuestionId, answer => answer, StringComparer.Ordinal);

    private static ScoreAnswer Explicit(
        string metricKey,
        double level0,
        double level1,
        double level2,
        double level3) =>
        new(
            $"explicit__{metricKey}",
            Score: level3 * 3,
            Confidence: 0.9,
            Probabilities: new Dictionary<int, double>
            {
                [0] = level0,
                [1] = level1,
                [2] = level2,
                [3] = level3,
            });

    private static ScoreAnswer Score(string questionId, double value) =>
        new(questionId, value, Confidence: 0.9);

    private static ChoiceAnswer Choice(string questionId, string choice, double probability) =>
        new(questionId, choice, Confidence: 0.9, Probability: probability);
}
