using System.Text.Json;
using NeighbourhoodExplorer.Api.Features.Judgments;

namespace NeighbourhoodExplorer.Api.Tests;

public sealed class JudgmentAnswerParserTests
{
    [Fact]
    public void Reads_the_probability_of_the_selected_choice()
    {
        using var document = JsonDocument.Parse("""
            {
              "answers": {
                "direction__cafes_density": {
                  "type": "choice",
                  "choice": "high",
                  "confidence": 0.55,
                  "probabilities": { "high": 0.70, "low": 0.07, "any": 0.23 }
                }
              }
            }
            """);

        var answers = JudgmentAnswerParser.Parse(document.RootElement);

        var choice = Assert.IsType<ChoiceAnswer>(answers["direction__cafes_density"]);
        Assert.Equal("high", choice.Choice);
        Assert.Equal(0.70, choice.Probability, precision: 6);
        Assert.Equal(0.55, choice.Confidence, precision: 6);
    }

    [Fact]
    public void Falls_back_to_the_reported_confidence_without_probabilities()
    {
        using var document = JsonDocument.Parse("""
            {
              "answers": {
                "direction__cafes_density": {
                  "type": "choice", "choice": "low", "confidence": 0.8
                }
              }
            }
            """);

        var answers = JudgmentAnswerParser.Parse(document.RootElement);

        var choice = Assert.IsType<ChoiceAnswer>(answers["direction__cafes_density"]);
        Assert.Equal(0.8, choice.Probability, precision: 6);
    }

    [Fact]
    public void Rejects_a_response_without_answers()
    {
        using var document = JsonDocument.Parse("""{ "model": "clef-flash" }""");

        var exception = Assert.Throws<JudgmentModelException>(
            () => JudgmentAnswerParser.Parse(document.RootElement));

        Assert.Equal("invalid_response", exception.Code);
    }

    [Fact]
    public void Rejects_a_probability_outside_the_unit_interval()
    {
        using var document = JsonDocument.Parse("""
            {
              "answers": {
                "gate__is_neighborhood_request": { "type": "noul", "noul": 1.4 }
              }
            }
            """);

        var exception = Assert.Throws<JudgmentModelException>(
            () => JudgmentAnswerParser.Parse(document.RootElement));

        Assert.Equal("invalid_response", exception.Code);
    }
}
