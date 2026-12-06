using NeighbourhoodExplorer.Api.Features.Matching;

namespace NeighbourhoodExplorer.Api.Tests;

public class NeighborhoodScoreCalculatorTests
{
    [Fact]
    public void Score_combines_weighted_satisfaction_and_exposes_contributions()
    {
        var ranking = NeighborhoodScoreCalculator.ScoreNeighborhoods(
            new NeighborhoodScoreRequest(
                Preferences:
                [
                    new MatchPreference("transport_accessibility", 0.9, MatchTarget.High),
                    new MatchPreference("noise", 0.6, MatchTarget.Low),
                    new MatchPreference("cafes_density", 0.5, MatchTarget.High),
                ],
                Neighborhoods:
                [
                    Neighborhood(1, ("transport_accessibility", 1), ("noise", 0.2), ("cafes_density", 1)),
                    Neighborhood(2, ("transport_accessibility", 0.5), ("noise", 0.5)),
                    Neighborhood(3, ("noise", 1)),
                ],
                Limit: 20));

        Assert.Equal("match-v1", ranking.MethodVersion);
        Assert.Equal([1L, 2L, 3L], ranking.Results.Select(result => result.NeighborhoodId));

        var first = ranking.Results[0];
        Assert.Equal(0.94, first.Score, 10);
        Assert.Equal(1, first.Coverage, 10);
        Assert.False(first.IsPartial);
        Assert.Equal(
            ["cafes_density", "noise", "transport_accessibility"],
            first.Contributions.Select(contribution => contribution.MetricKey));
        Assert.Equal(0.94, first.Contributions.Sum(contribution => contribution.Contribution), 10);
        Assert.Equal(["cafes_density", "transport_accessibility"], first.Strengths);
        Assert.Empty(first.Weaknesses);

        var second = ranking.Results[1];
        Assert.Equal(0.5, second.Score, 10);
        Assert.Equal(0.75, second.Coverage, 10);
        Assert.False(second.IsPartial);
        Assert.Equal(["noise", "transport_accessibility"], second.Strengths);
        Assert.Empty(second.Weaknesses);

        var third = ranking.Results[2];
        Assert.Equal(0, third.Score, 10);
        Assert.Equal(0.3, third.Coverage, 10);
        Assert.True(third.IsPartial);
        Assert.Empty(third.Strengths);
        Assert.Equal(["noise"], third.Weaknesses);
    }

    [Fact]
    public void Filters_partial_results_when_housing_price_per_m2_is_scorable()
    {
        var ranking = NeighborhoodScoreCalculator.ScoreNeighborhoods(
            new NeighborhoodScoreRequest(
                Preferences:
                [
                    new MatchPreference("housing_price_per_m2", 1, MatchTarget.Low),
                    new MatchPreference("cafes_density", 1, MatchTarget.High),
                ],
                Neighborhoods:
                [
                    // Partial + higher score on cafes; filtered when housing is scorable.
                    Neighborhood(2, ("cafes_density", 1)),
                    Neighborhood(1, ("cafes_density", 0.5), ("housing_price_per_m2", 0.5)),
                ],
                Limit: 20));

        var single = Assert.Single(ranking.Results);
        Assert.Equal(1L, single.NeighborhoodId);
        Assert.False(single.IsPartial);
        Assert.Equal(1, single.Coverage, 10);
        Assert.Contains(single.Contributions, contribution => contribution.MetricKey == "housing_price_per_m2");
        Assert.DoesNotContain(single.Contributions, contribution => contribution.Normalized == 0);
    }

    [Fact]
    public void Keeps_partial_results_when_housing_price_per_m2_is_not_scorable()
    {
        var ranking = NeighborhoodScoreCalculator.ScoreNeighborhoods(
            new NeighborhoodScoreRequest(
                Preferences:
                [
                    new MatchPreference("cafes_density", 1, MatchTarget.High),
                    new MatchPreference("greenery", 1, MatchTarget.High),
                ],
                Neighborhoods:
                [
                    Neighborhood(1, ("cafes_density", 1)),
                ],
                Limit: 20));

        var single = Assert.Single(ranking.Results);
        Assert.True(single.IsPartial);
        Assert.Equal(1, single.Score, 10);
    }

    [Fact]
    public void Housing_price_per_m2_target_any_does_not_filter_partial()
    {
        var ranking = NeighborhoodScoreCalculator.ScoreNeighborhoods(
            new NeighborhoodScoreRequest(
                Preferences:
                [
                    new MatchPreference("housing_price_per_m2", 1, MatchTarget.Any),
                    new MatchPreference("cafes_density", 1, MatchTarget.High),
                ],
                Neighborhoods:
                [
                    Neighborhood(1, ("cafes_density", 1)),
                ],
                Limit: 20));

        Assert.Single(ranking.Results);
    }

    [Fact]
    public void Missing_housing_is_not_treated_as_zero_when_housing_is_not_scorable_for_that_neighborhood()
    {
        var ranking = NeighborhoodScoreCalculator.ScoreNeighborhoods(
            new NeighborhoodScoreRequest(
                Preferences:
                [
                    new MatchPreference("cafes_density", 1, MatchTarget.High),
                ],
                Neighborhoods:
                [
                    Neighborhood(1, ("cafes_density", 0.2), ("housing_price_per_m2", 0.9)),
                    Neighborhood(2, ("cafes_density", 0.2)),
                ],
                Limit: 20));

        var first = ranking.Results[0];
        var second = ranking.Results[1];
        Assert.Equal(first.Score, second.Score, 10);
        Assert.Equal(1L, first.NeighborhoodId);
        Assert.Equal(2L, second.NeighborhoodId);
    }

    [Fact]
    public void Any_and_zero_weight_preferences_do_not_affect_the_score()
    {
        var ranking = NeighborhoodScoreCalculator.ScoreNeighborhoods(
            new NeighborhoodScoreRequest(
                Preferences:
                [
                    new MatchPreference("cafes_density", 1, MatchTarget.High),
                    new MatchPreference("nightlife", 1, MatchTarget.Any),
                    new MatchPreference("greenery", 0, MatchTarget.High),
                ],
                Neighborhoods:
                [
                    Neighborhood(1, ("cafes_density", 0.8), ("nightlife", 1), ("greenery", 0)),
                ],
                Limit: 20));

        var result = Assert.Single(ranking.Results);
        Assert.Equal(0.8, result.Score, 10);
        Assert.Equal(1, result.Coverage, 10);
        var contribution = Assert.Single(result.Contributions);
        Assert.Equal("cafes_density", contribution.MetricKey);
    }

    [Fact]
    public void Limit_keeps_only_the_best_ranked_neighborhoods()
    {
        var ranking = NeighborhoodScoreCalculator.ScoreNeighborhoods(
            new NeighborhoodScoreRequest(
                Preferences: [new MatchPreference("cafes_density", 1, MatchTarget.High)],
                Neighborhoods:
                [
                    Neighborhood(1, ("cafes_density", 0.2)),
                    Neighborhood(2, ("cafes_density", 0.9)),
                    Neighborhood(3, ("cafes_density", 0.5)),
                ],
                Limit: 2));

        Assert.Equal([2L, 3L], ranking.Results.Select(result => result.NeighborhoodId));
    }

    [Fact]
    public void Equal_scores_are_ordered_by_neighborhood_id()
    {
        var ranking = NeighborhoodScoreCalculator.ScoreNeighborhoods(
            new NeighborhoodScoreRequest(
                Preferences: [new MatchPreference("cafes_density", 1, MatchTarget.High)],
                Neighborhoods:
                [
                    Neighborhood(7, ("cafes_density", 0.5)),
                    Neighborhood(3, ("cafes_density", 0.5)),
                ],
                Limit: 20));

        Assert.Equal([3L, 7L], ranking.Results.Select(result => result.NeighborhoodId));
    }

    [Fact]
    public void A_neighborhood_without_any_value_is_partial_and_last()
    {
        var ranking = NeighborhoodScoreCalculator.ScoreNeighborhoods(
            new NeighborhoodScoreRequest(
                Preferences: [new MatchPreference("cafes_density", 1, MatchTarget.High)],
                Neighborhoods:
                [
                    Neighborhood(1),
                    Neighborhood(2, ("cafes_density", 0.1)),
                ],
                Limit: 20));

        Assert.Equal([2L, 1L], ranking.Results.Select(result => result.NeighborhoodId));
        var empty = ranking.Results[1];
        Assert.Equal(0, empty.Score, 10);
        Assert.Equal(0, empty.Coverage, 10);
        Assert.True(empty.IsPartial);
        Assert.Empty(empty.Contributions);
    }

    [Fact]
    public void Permuting_preferences_does_not_change_the_result()
    {
        MatchPreference[] preferences =
        [
            new("transport_accessibility", 0.9, MatchTarget.High),
            new("noise", 0.6, MatchTarget.Low),
            new("cafes_density", 0.5, MatchTarget.High),
        ];
        NeighborhoodMetricValues[] neighborhoods =
        [
            Neighborhood(1, ("transport_accessibility", 0.8), ("noise", 0.3), ("cafes_density", 0.6)),
            Neighborhood(2, ("transport_accessibility", 0.4), ("noise", 0.7)),
        ];

        var straight = NeighborhoodScoreCalculator.ScoreNeighborhoods(
            new NeighborhoodScoreRequest(preferences, neighborhoods, 20));
        var reversed = NeighborhoodScoreCalculator.ScoreNeighborhoods(
            new NeighborhoodScoreRequest(preferences.Reverse().ToList(), neighborhoods, 20));

        Assert.Equal(Describe(straight), Describe(reversed));
    }

    [Fact]
    public void Scaling_all_weights_does_not_change_the_result()
    {
        MatchPreference[] preferences =
        [
            new("transport_accessibility", 0.9, MatchTarget.High),
            new("noise", 0.6, MatchTarget.Low),
        ];
        MatchPreference[] scaled =
        [
            new("transport_accessibility", 2.7, MatchTarget.High),
            new("noise", 1.8, MatchTarget.Low),
        ];
        NeighborhoodMetricValues[] neighborhoods =
        [
            Neighborhood(1, ("transport_accessibility", 0.8), ("noise", 0.3)),
        ];

        var straight = NeighborhoodScoreCalculator.ScoreNeighborhoods(
            new NeighborhoodScoreRequest(preferences, neighborhoods, 20));
        var rescaled = NeighborhoodScoreCalculator.ScoreNeighborhoods(
            new NeighborhoodScoreRequest(scaled, neighborhoods, 20));

        Assert.Equal(Describe(straight), Describe(rescaled));
    }

    [Fact]
    public void Generated_rankings_keep_the_documented_invariants()
    {
        var random = new Random(20261129);
        string[] metricKeys = ["cafes_density", "greenery", "noise", "transport_accessibility"];

        for (var iteration = 0; iteration < 200; iteration++)
        {
            var preferences = metricKeys
                .Select(metricKey => new MatchPreference(
                    metricKey,
                    Math.Round(random.NextDouble(), 2),
                    (MatchTarget)random.Next(0, 3)))
                .ToList();

            if (!preferences.Any(
                    preference => preference.Target != MatchTarget.Any && preference.Weight > 0))
            {
                preferences[0] = preferences[0] with { Weight = 0.5, Target = MatchTarget.High };
            }

            var neighborhoods = Enumerable.Range(1, 20)
                .Select(id => Neighborhood(
                    id,
                    metricKeys
                        .Where(_ => random.NextDouble() > 0.25)
                        .Select(metricKey => (metricKey, random.NextDouble()))
                        .ToArray()))
                .ToList();

            var first = NeighborhoodScoreCalculator.ScoreNeighborhoods(
                new NeighborhoodScoreRequest(preferences, neighborhoods, 10));
            var second = NeighborhoodScoreCalculator.ScoreNeighborhoods(
                new NeighborhoodScoreRequest(preferences, neighborhoods, 10));

            Assert.Equal(Describe(first), Describe(second));
            Assert.True(first.Results.Count <= 10);
            Assert.True(first.Results
                .Zip(first.Results.Skip(1))
                .All(pair => pair.First.Score >= pair.Second.Score));

            foreach (var result in first.Results)
            {
                Assert.InRange(result.Score, 0, 1);
                Assert.InRange(result.Coverage, 0, 1);
                Assert.Equal(result.Score, result.Contributions.Sum(item => item.Contribution), 10);
            }
        }
    }

    [Fact]
    public void Increasing_a_high_value_never_lowers_the_score_and_increasing_a_low_value_never_raises_it()
    {
        var random = new Random(20261130);

        for (var iteration = 0; iteration < 200; iteration++)
        {
            var value = random.NextDouble();
            var increase = value + (1 - value) * random.NextDouble();

            var highBefore = ScoreOne(
                new MatchPreference("cafes_density", 1, MatchTarget.High), value);
            var highAfter = ScoreOne(
                new MatchPreference("cafes_density", 1, MatchTarget.High), increase);
            var lowBefore = ScoreOne(
                new MatchPreference("noise", 1, MatchTarget.Low), value);
            var lowAfter = ScoreOne(
                new MatchPreference("noise", 1, MatchTarget.Low), increase);

            Assert.True(highAfter >= highBefore);
            Assert.True(lowAfter <= lowBefore);
        }
    }

    [Fact]
    public void Reference_satisfaction_is_one_minus_the_distance_to_the_target()
    {
        var ranking = NeighborhoodScoreCalculator.ScoreNeighborhoods(
            new NeighborhoodScoreRequest(
                Preferences: [new MatchPreference("cafes_density", 1, MatchTarget.Reference, 0.5)],
                Neighborhoods:
                [
                    Neighborhood(1, ("cafes_density", 0.5)),
                    Neighborhood(2, ("cafes_density", 0.75)),
                    Neighborhood(3, ("cafes_density", 0.1)),
                ],
                Limit: 20));

        Assert.Equal([1L, 2L, 3L], ranking.Results.Select(result => result.NeighborhoodId));
        Assert.Equal(1, ranking.Results[0].Score, 10);
        Assert.Equal(0.75, ranking.Results[1].Score, 10);
        Assert.Equal(0.6, ranking.Results[2].Score, 10);
        Assert.Equal(["cafes_density"], ranking.Results[0].Strengths);
    }

    [Fact]
    public void The_reference_neighborhood_is_excluded_from_the_results()
    {
        var ranking = NeighborhoodScoreCalculator.ScoreNeighborhoods(
            new NeighborhoodScoreRequest(
                Preferences: [new MatchPreference("cafes_density", 1, MatchTarget.Reference, 0.5)],
                Neighborhoods:
                [
                    Neighborhood(1, ("cafes_density", 0.5)),
                    Neighborhood(2, ("cafes_density", 0.75)),
                ],
                Limit: 20,
                ReferenceNeighborhoodId: 1));

        Assert.Equal([2L], ranking.Results.Select(result => result.NeighborhoodId));
    }

    [Fact]
    public void Reference_satisfaction_is_symmetric_around_the_target()
    {
        var random = new Random(20261130);

        for (var iteration = 0; iteration < 200; iteration++)
        {
            var target = random.NextDouble();
            var distance = random.NextDouble() * Math.Min(target, 1 - target);
            var preference = new MatchPreference("cafes_density", 1, MatchTarget.Reference, target);

            var below = ScoreOne(preference, target - distance);
            var above = ScoreOne(preference, target + distance);

            Assert.Equal(below, above, 10);
            Assert.InRange(below, 0, 1);
        }
    }

    private static double ScoreOne(MatchPreference preference, double value) =>
        NeighborhoodScoreCalculator.ScoreNeighborhoods(
            new NeighborhoodScoreRequest(
                [preference],
                [Neighborhood(1, (preference.MetricKey, value))],
                1))
            .Results
            .Single()
            .Score;

    private static NeighborhoodMetricValues Neighborhood(
        long id,
        params (string MetricKey, double Normalized)[] values) =>
        new(
            id,
            values.ToDictionary(
                value => value.MetricKey,
                value => value.Normalized,
                StringComparer.Ordinal));

    private static string Describe(MatchRanking ranking) =>
        string.Join(
            "|",
            ranking.Results.Select(result =>
                $"{result.NeighborhoodId}:{Math.Round(result.Score, 12)}:{Math.Round(result.Coverage, 12)}:{result.IsPartial}:" +
                $"{string.Join(",", result.Contributions.Select(item => $"{item.MetricKey}={Math.Round(item.Contribution, 12)}"))}:" +
                $"{string.Join(",", result.Strengths)}:{string.Join(",", result.Weaknesses)}"));
}
