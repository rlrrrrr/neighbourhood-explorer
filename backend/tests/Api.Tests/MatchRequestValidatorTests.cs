using NeighbourhoodExplorer.Api.Features.Matching;

using NeighbourhoodExplorer.Api.Http;

namespace NeighbourhoodExplorer.Api.Tests;

public class MatchRequestValidatorTests
{
    [Fact]
    public void Accepts_a_valid_request_and_parses_targets()
    {
        var result = MatchRequestValidator.Validate(
            Request(
                new MatchPreferenceRequest("transport_accessibility", 0.9, "high"),
                new MatchPreferenceRequest("noise", 0.6, " LOW "),
                new MatchPreferenceRequest("cafes_density", 0.5, "any")));

        Assert.True(result.IsValid);
        var criteria = Assert.IsType<MatchCriteria>(result.Value);
        Assert.Equal(20, criteria.Limit);
        Assert.Equal(MatchTarget.High, criteria.Preferences[0].Target);
        Assert.Equal(MatchTarget.Low, criteria.Preferences[1].Target);
        Assert.Equal(MatchTarget.Any, criteria.Preferences[2].Target);
    }

    [Fact]
    public void Accepts_an_explicit_limit()
    {
        var result = MatchRequestValidator.Validate(
            Request(new MatchPreferenceRequest("noise", 1, "low")) with { Limit = 5 });

        Assert.True(result.IsValid);
        Assert.Equal(5, result.Value!.Limit);
    }

    [Fact]
    public void Rejects_a_missing_body()
    {
        AssertRejected(MatchRequestValidator.Validate(null), "invalid_request");
    }

    [Fact]
    public void Rejects_an_empty_preference_list()
    {
        AssertRejected(MatchRequestValidator.Validate(Request()), "preferences_required");
    }

    [Fact]
    public void Rejects_too_many_preferences()
    {
        var preferences = Enumerable.Range(0, MatchRequestValidator.MaxPreferences + 1)
            .Select(index => new MatchPreferenceRequest($"metric_{index}", 1, "high"))
            .ToArray();

        AssertRejected(MatchRequestValidator.Validate(Request(preferences)), "too_many_preferences");
    }

    [Fact]
    public void Rejects_a_duplicate_metric()
    {
        AssertRejected(
            MatchRequestValidator.Validate(
                Request(
                    new MatchPreferenceRequest("noise", 1, "low"),
                    new MatchPreferenceRequest("noise", 0.5, "high"))),
            "duplicate_metric");
    }

    [Fact]
    public void Rejects_an_empty_metric_key()
    {
        AssertRejected(
            MatchRequestValidator.Validate(
                Request(new MatchPreferenceRequest(" ", 1, "high"))),
            "invalid_preference");
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(1.1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Rejects_an_out_of_range_weight(double weight)
    {
        AssertRejected(
            MatchRequestValidator.Validate(
                Request(new MatchPreferenceRequest("noise", weight, "low"))),
            "invalid_weight");
    }

    [Fact]
    public void Rejects_an_unknown_target()
    {
        AssertRejected(
            MatchRequestValidator.Validate(
                Request(new MatchPreferenceRequest("noise", 1, "medium"))),
            "invalid_target");
    }

    [Fact]
    public void Rejects_a_request_without_a_scorable_preference()
    {
        AssertRejected(
            MatchRequestValidator.Validate(
                Request(
                    new MatchPreferenceRequest("noise", 1, "any"),
                    new MatchPreferenceRequest("greenery", 0, "high"))),
            "no_scorable_preference");
    }

    [Fact]
    public void Accepts_a_reference_without_explicit_preferences()
    {
        var result = MatchRequestValidator.Validate(
            new MatchRequest(
                CityId: 34,
                Preferences: null,
                Limit: null,
                Reference: new MatchReferenceRequest(
                    NeighborhoodId: 42,
                    Adjustments:
                    [
                        new MatchAdjustmentRequest("noise", "less"),
                        new MatchAdjustmentRequest("cafes_density", " MORE "),
                    ])));

        Assert.True(result.IsValid);
        var criteria = Assert.IsType<MatchCriteria>(result.Value);
        Assert.Empty(criteria.Preferences);
        var reference = Assert.IsType<MatchReferenceCriteria>(criteria.Reference);
        Assert.Equal(42, reference.NeighborhoodId);
        Assert.Equal(ReferenceAdjustment.Less, reference.Adjustments["noise"]);
        Assert.Equal(ReferenceAdjustment.More, reference.Adjustments["cafes_density"]);
    }

    [Fact]
    public void Rejects_a_reference_without_a_valid_neighborhood_id()
    {
        AssertRejected(
            MatchRequestValidator.Validate(
                new MatchRequest(34, null, null, new MatchReferenceRequest(0, null))),
            "invalid_reference");
    }

    [Theory]
    [InlineData("up")]
    [InlineData("")]
    public void Rejects_an_invalid_adjustment(string adjustment)
    {
        AssertRejected(
            MatchRequestValidator.Validate(
                new MatchRequest(
                    34,
                    null,
                    null,
                    new MatchReferenceRequest(42, [new MatchAdjustmentRequest("noise", adjustment)]))),
            "invalid_adjustment");
    }

    [Fact]
    public void Rejects_a_duplicate_adjustment()
    {
        AssertRejected(
            MatchRequestValidator.Validate(
                new MatchRequest(
                    34,
                    null,
                    null,
                    new MatchReferenceRequest(
                        42,
                        [
                            new MatchAdjustmentRequest("noise", "less"),
                            new MatchAdjustmentRequest("noise", "more"),
                        ]))),
            "duplicate_adjustment");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void Rejects_an_out_of_range_limit(int limit)
    {
        AssertRejected(
            MatchRequestValidator.Validate(
                Request(new MatchPreferenceRequest("noise", 1, "low")) with { Limit = limit }),
            "invalid_limit");
    }

    private static MatchRequest Request(params MatchPreferenceRequest?[] preferences) =>
        new(CityId: 34, Preferences: preferences, Limit: null);

    private static void AssertRejected(ValidationResult<MatchCriteria> result, string expectedCode)
    {
        Assert.False(result.IsValid);
        Assert.Null(result.Value);
        Assert.Equal(expectedCode, result.ErrorCode);
        Assert.False(string.IsNullOrWhiteSpace(result.ErrorDetail));
    }
}
