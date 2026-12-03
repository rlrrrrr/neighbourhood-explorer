using NeighbourhoodExplorer.Api.Features.Judgments;
using NeighbourhoodExplorer.Api.Features.Matching;

namespace NeighbourhoodExplorer.Api.Tests;

public sealed class PreferenceReaderTests
{
    private static readonly IReadOnlyDictionary<string, string> HigherIsBetter =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["cafes_density"] = "higher_is_better",
            ["greenery"] = "higher_is_better",
            ["population_density"] = "lower_is_better",
            ["restaurant_density"] = "higher_is_better",
        };

    [Fact]
    public void Reads_an_explicit_preference_with_its_weight_and_direction()
    {
        var read = Read(
            importance: [Score("importance__cafes_density", 3.2)],
            directions: [Choice("direction__cafes_density", "high", 0.9)],
            metricKeys: ["cafes_density"]);

        var preference = Assert.Single(read.Preferences);
        Assert.Equal("cafes_density", preference.MetricKey);
        Assert.Equal(0.8, preference.Weight, precision: 6);
        Assert.Equal(MatchTarget.High, preference.Target);
    }

    [Fact]
    public void Uses_the_metric_default_polarity_for_an_any_direction()
    {
        var read = Read(
            importance: [Score("importance__population_density", 3.2)],
            directions: [Choice("direction__population_density", "any", 0.9)],
            metricKeys: ["population_density"]);

        var preference = Assert.Single(read.Preferences);
        Assert.Equal(MatchTarget.Low, preference.Target);
    }

    [Fact]
    public void Drops_an_uncertain_direction_and_lists_it_for_clarification()
    {
        var read = Read(
            importance: [Score("importance__cafes_density", 3.2)],
            directions: [Choice("direction__cafes_density", "high", 0.5)],
            metricKeys: ["cafes_density"]);

        Assert.Empty(read.Preferences);
        Assert.Equal(["cafes_density"], read.UncertainMetrics);
    }

    [Fact]
    public void Keeps_a_preference_under_the_minimum_weight_out_of_the_score()
    {
        var read = Read(
            importance: [Score("importance__cafes_density", 0.4)],
            directions: [Choice("direction__cafes_density", "high", 0.9)],
            metricKeys: ["cafes_density"]);

        Assert.Empty(read.Preferences);
        Assert.Empty(read.UncertainMetrics);
    }

    [Fact]
    public void Derives_preferences_from_an_active_concept()
    {
        var read = Read(
            concepts: [Score("concept__calm", 3.4)],
            metricKeys: ["population_density", "greenery", "restaurant_density"]);

        Assert.Equal(["calm"], read.ApproximatedConcepts);
        var population = Assert.Single(
            read.Preferences,
            preference => preference.MetricKey == "population_density");
        Assert.Equal(MatchTarget.Low, population.Target);
        Assert.Equal(0.425, population.Weight, precision: 6);
        Assert.DoesNotContain(
            read.Preferences,
            preference => preference.MetricKey == "restaurant_density");
    }

    [Fact]
    public void An_explicit_preference_overrides_the_concept_on_the_same_metric()
    {
        var read = Read(
            concepts: [Score("concept__calm", 3.4)],
            importance: [Score("importance__population_density", 3.6)],
            directions: [Choice("direction__population_density", "high", 0.9)],
            metricKeys: ["population_density"]);

        var preference = Assert.Single(
            read.Preferences,
            candidate => candidate.MetricKey == "population_density");
        Assert.Equal(MatchTarget.High, preference.Target);
        Assert.Equal(0.9, preference.Weight, precision: 6);
    }

    [Fact]
    public void Reports_opposing_concepts_on_the_same_metric()
    {
        var read = Read(
            concepts: [Score("concept__calm", 3.4), Score("concept__lively", 3.4)],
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
            importance: metricKeys
                .Select(metricKey => Score($"importance__{metricKey}", 3.2))
                .ToList(),
            directions: metricKeys
                .Select(metricKey => Choice($"direction__{metricKey}", "high", 0.9))
                .ToList(),
            metricKeys: metricKeys);

        Assert.Equal(8, read.Preferences.Count);
        Assert.Equal(
            read.Preferences
                .Select(preference => preference.MetricKey)
                .OrderBy(metricKey => metricKey, StringComparer.Ordinal),
            read.Preferences.Select(preference => preference.MetricKey));
    }

    private static PreferenceReadResult Read(
        IReadOnlyList<JudgmentAnswer>? concepts = null,
        IReadOnlyList<JudgmentAnswer>? importance = null,
        IReadOnlyList<JudgmentAnswer>? directions = null,
        IReadOnlyList<string>? metricKeys = null,
        IReadOnlyDictionary<string, string>? polarities = null)
    {
        var keys = metricKeys ?? ["cafes_density"];

        return PreferenceReader.Read(new PreferenceReadRequest(
            new Dictionary<string, JudgmentAnswer>(StringComparer.Ordinal)
            {
                ["gate__is_neighborhood_request"] = new YesNoAnswer(
                    "gate__is_neighborhood_request", 0.95),
                ["gate__mentions_reference"] = new YesNoAnswer(
                    "gate__mentions_reference", 0.1),
                ["gate__mentions_unsupported_price"] = new YesNoAnswer(
                    "gate__mentions_unsupported_price", 0.1),
            },
            Answers(concepts),
            Answers(importance),
            Answers(directions),
            polarities ?? HigherIsBetter,
            keys));
    }

    private static IReadOnlyDictionary<string, JudgmentAnswer> Answers(
        IReadOnlyList<JudgmentAnswer>? answers) =>
        (answers ?? [])
            .ToDictionary(answer => answer.QuestionId, answer => answer, StringComparer.Ordinal);

    private static ScoreAnswer Score(string questionId, double value) =>
        new(questionId, value, Confidence: 0.9);

    private static ChoiceAnswer Choice(string questionId, string choice, double probability) =>
        new(questionId, choice, Confidence: 0.9, Probability: probability);
}
