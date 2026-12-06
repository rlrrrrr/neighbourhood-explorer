using NeighbourhoodExplorer.Api.Features.Matching;

namespace NeighbourhoodExplorer.Api.Tests;

public class ReferenceCriteriaBuilderTests
{
    [Fact]
    public void Builds_one_reference_criterion_per_metric_with_the_default_weight()
    {
        var criteria = ReferenceCriteriaBuilder.Build(
            new ReferenceCriteriaRequest(
                ExplicitPreferences: [],
                ReferenceValues: Values(("cafes_density", 0.8), ("noise", 0.2)),
                Adjustments: Adjustments()));

        Assert.Equal(["cafes_density", "noise"], criteria.Select(criterion => criterion.MetricKey));
        Assert.All(criteria, criterion =>
        {
            Assert.Equal(MatchTarget.Reference, criterion.Target);
            Assert.Equal(ReferenceCriteriaBuilder.DefaultWeight, criterion.Weight);
        });
        Assert.Equal(0.8, criteria[0].ReferenceTarget);
        Assert.Equal(0.2, criteria[1].ReferenceTarget);
    }

    [Fact]
    public void Explicit_criteria_win_over_the_reference_for_the_same_metric()
    {
        var criteria = ReferenceCriteriaBuilder.Build(
            new ReferenceCriteriaRequest(
                ExplicitPreferences: [new MatchPreference("cafes_density", 1, MatchTarget.Low)],
                ReferenceValues: Values(("cafes_density", 0.8), ("noise", 0.2)),
                Adjustments: Adjustments()));

        var criterion = Assert.Single(criteria);
        Assert.Equal("noise", criterion.MetricKey);
    }

    [Fact]
    public void An_any_or_zero_weight_explicit_preference_does_not_block_the_reference()
    {
        var criteria = ReferenceCriteriaBuilder.Build(
            new ReferenceCriteriaRequest(
                ExplicitPreferences:
                [
                    new MatchPreference("cafes_density", 1, MatchTarget.Any),
                    new MatchPreference("noise", 0, MatchTarget.High),
                ],
                ReferenceValues: Values(("cafes_density", 0.8), ("noise", 0.2)),
                Adjustments: Adjustments()));

        Assert.Equal(["cafes_density", "noise"], criteria.Select(criterion => criterion.MetricKey));
    }

    [Theory]
    [InlineData(ReferenceAdjustment.Same, 0.5)]
    [InlineData(ReferenceAdjustment.More, 0.75)]
    [InlineData(ReferenceAdjustment.Less, 0.25)]
    public void Adjustments_shift_the_target(ReferenceAdjustment adjustment, double expected)
    {
        var criteria = ReferenceCriteriaBuilder.Build(
            new ReferenceCriteriaRequest(
                ExplicitPreferences: [],
                ReferenceValues: Values(("cafes_density", 0.5)),
                Adjustments: new Dictionary<string, ReferenceAdjustment>
                {
                    ["cafes_density"] = adjustment,
                }));

        Assert.Equal(expected, Assert.Single(criteria).ReferenceTarget);
    }

    [Theory]
    [InlineData(0.9, ReferenceAdjustment.More, 1)]
    [InlineData(0.1, ReferenceAdjustment.Less, 0)]
    public void Targets_are_clamped_between_zero_and_one(
        double value,
        ReferenceAdjustment adjustment,
        double expected)
    {
        var criteria = ReferenceCriteriaBuilder.Build(
            new ReferenceCriteriaRequest(
                ExplicitPreferences: [],
                ReferenceValues: Values(("cafes_density", value)),
                Adjustments: new Dictionary<string, ReferenceAdjustment>
                {
                    ["cafes_density"] = adjustment,
                }));

        Assert.Equal(expected, Assert.Single(criteria).ReferenceTarget);
    }

    [Fact]
    public void Ignores_non_finite_reference_values()
    {
        var criteria = ReferenceCriteriaBuilder.Build(
            new ReferenceCriteriaRequest(
                ExplicitPreferences: [],
                ReferenceValues: Values(
                    ("cafes_density", double.NaN),
                    ("noise", double.PositiveInfinity),
                    ("greenery", 0.4)),
                Adjustments: Adjustments()));

        var criterion = Assert.Single(criteria);
        Assert.Equal("greenery", criterion.MetricKey);
    }

    private static IReadOnlyDictionary<string, double> Values(
        params (string MetricKey, double Value)[] values) =>
        values.ToDictionary(
            value => value.MetricKey,
            value => value.Value,
            StringComparer.Ordinal);

    private static IReadOnlyDictionary<string, ReferenceAdjustment> Adjustments() =>
        new Dictionary<string, ReferenceAdjustment>(StringComparer.Ordinal);
}
