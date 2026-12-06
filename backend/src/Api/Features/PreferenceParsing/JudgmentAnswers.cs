using System.Text.Json;

namespace NeighbourhoodExplorer.Api.Features.PreferenceParsing;

public abstract record JudgmentAnswer(string QuestionId);

public sealed record YesNoAnswer(string QuestionId, double Probability) : JudgmentAnswer(QuestionId);

public sealed record ChoiceAnswer(
    string QuestionId,
    string Choice,
    double Confidence,
    double Probability) : JudgmentAnswer(QuestionId);

public sealed record ScoreAnswer(
    string QuestionId,
    double Score,
    double Confidence,
    IReadOnlyDictionary<int, double>? Probabilities = null) : JudgmentAnswer(QuestionId);

public static class JudgmentAnswerParser
{
    public static IReadOnlyDictionary<string, JudgmentAnswer> Parse(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("answers", out var answers)
            || answers.ValueKind != JsonValueKind.Object)
        {
            throw Invalid("La réponse du modèle ne contient pas d'objet « answers ».");
        }

        var parsed = new Dictionary<string, JudgmentAnswer>(StringComparer.Ordinal);

        foreach (var answer in answers.EnumerateObject())
        {
            parsed[answer.Name] = ParseAnswer(answer.Name, answer.Value);
        }

        return parsed;
    }

    private static JudgmentAnswer ParseAnswer(string questionId, JsonElement answer)
    {
        if (answer.ValueKind != JsonValueKind.Object
            || !answer.TryGetProperty("type", out var type)
            || type.ValueKind != JsonValueKind.String)
        {
            throw Invalid($"La réponse à {questionId} n'a pas de type.");
        }

        return type.GetString() switch
        {
            "noul" => new YesNoAnswer(questionId, ReadProbability(answer, questionId, "noul")),
            "choice" => ParseChoice(questionId, answer),
            "score" => new ScoreAnswer(
                questionId,
                ReadScore(answer, questionId),
                ReadProbability(answer, questionId, "confidence"),
                ReadScoreProbabilities(answer, questionId)),
            var unknown => throw Invalid($"Type de réponse inconnu « {unknown} » pour {questionId}."),
        };
    }

    private static ChoiceAnswer ParseChoice(string questionId, JsonElement answer)
    {
        var choice = answer.TryGetProperty("choice", out var value)
            && value.ValueKind == JsonValueKind.String
                ? value.GetString() ?? ""
                : throw Invalid($"La réponse à {questionId} n'a pas de choix.");

        var confidence = ReadProbability(answer, questionId, "confidence");
        var probability = ReadChoiceProbability(answer, choice) ?? confidence;
        return new ChoiceAnswer(questionId, choice, confidence, probability);
    }

    private static double? ReadChoiceProbability(JsonElement answer, string choice)
    {
        if (!answer.TryGetProperty("probabilities", out var probabilities)
            || probabilities.ValueKind != JsonValueKind.Object
            || !probabilities.TryGetProperty(choice, out var value)
            || value.ValueKind != JsonValueKind.Number
            || !value.TryGetDouble(out var probability)
            || !double.IsFinite(probability)
            || probability is < 0 or > 1)
        {
            return null;
        }

        return probability;
    }

    private static IReadOnlyDictionary<int, double>? ReadScoreProbabilities(
        JsonElement answer,
        string questionId)
    {
        if (!answer.TryGetProperty("probabilities", out var probabilities)
            || probabilities.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var parsed = new Dictionary<int, double>();
        foreach (var entry in probabilities.EnumerateObject())
        {
            if (!int.TryParse(entry.Name, out var level)
                || entry.Value.ValueKind != JsonValueKind.Number
                || !entry.Value.TryGetDouble(out var probability)
                || !double.IsFinite(probability)
                || probability is < 0 or > 1)
            {
                throw Invalid(
                    $"La réponse à {questionId} a une probabilité invalide pour le niveau {entry.Name}.");
            }

            parsed[level] = probability;
        }

        return parsed;
    }

    private static double ReadScore(JsonElement answer, string questionId)
    {
        if (!answer.TryGetProperty("score", out var score)
            || score.ValueKind != JsonValueKind.Number
            || !score.TryGetDouble(out var value)
            || !double.IsFinite(value)
            || value < 0)
        {
            throw Invalid($"La réponse à {questionId} n'a pas de score valide.");
        }

        return value;
    }

    private static double ReadProbability(JsonElement answer, string questionId, string property)
    {
        if (!answer.TryGetProperty(property, out var element)
            || element.ValueKind != JsonValueKind.Number
            || !element.TryGetDouble(out var value)
            || !double.IsFinite(value)
            || value is < 0 or > 1)
        {
            throw Invalid($"La réponse à {questionId} n'a pas de « {property} » entre 0 et 1.");
        }

        return value;
    }

    private static JudgmentModelException Invalid(string detail) =>
        new("invalid_response", detail);
}
