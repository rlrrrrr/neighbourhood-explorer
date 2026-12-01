using NeighbourhoodExplorer.Api.Features.Reviews;
using NeighbourhoodExplorer.Api.Features.Reviews.Contracts;
using Xunit;

namespace NeighbourhoodExplorer.Api.Tests;

public sealed class ReviewInputValidatorTests
{
    [Fact]
    public void Valid_review_is_accepted_and_trimmed()
    {
        var request = new UpsertReviewRequest(
            Rating: 5,
            Tags: [" quiet ", "cafes", "QUIET", ""],
            Body: "  Calm streets and great coffee.  ");

        var (value, errors) = ReviewInputValidator.Validate(request);

        Assert.Empty(errors);
        Assert.NotNull(value);
        Assert.Equal(5, value.Rating);
        Assert.Equal("Calm streets and great coffee.", value.Body);
        Assert.Equal(["quiet", "cafes"], value.Tags);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Rating_outside_one_to_five_is_rejected(int rating)
    {
        var request = new UpsertReviewRequest(rating, null, "Nice area");

        var (value, errors) = ReviewInputValidator.Validate(request);

        Assert.Null(value);
        Assert.Contains("rating_invalid", errors);
    }

    [Fact]
    public void Empty_or_oversized_body_is_rejected()
    {
        var emptyResult = ReviewInputValidator.Validate(new UpsertReviewRequest(4, null, "   "));
        Assert.Null(emptyResult.Value);
        Assert.Contains("body_invalid", emptyResult.Errors);

        var longBody = new string('a', ReviewInputValidator.MaxBodyLength + 1);
        var longResult = ReviewInputValidator.Validate(new UpsertReviewRequest(4, null, longBody));
        Assert.Null(longResult.Value);
        Assert.Contains("body_invalid", longResult.Errors);
    }

    [Fact]
    public void More_than_three_tags_is_rejected()
    {
        var request = new UpsertReviewRequest(
            4,
            ["quiet", "cafes", "parks", "transit"],
            "Good neighborhood");

        var (value, errors) = ReviewInputValidator.Validate(request);

        Assert.Null(value);
        Assert.Contains("too_many_tags", errors);
    }
}
