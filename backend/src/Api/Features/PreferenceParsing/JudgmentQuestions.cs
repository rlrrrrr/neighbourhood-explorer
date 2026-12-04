using System.Text.Json.Nodes;

namespace NeighbourhoodExplorer.Api.Features.PreferenceParsing;

public enum JudgmentQuestionType
{
    YesNo,
    Choice,
    Score,
}

public sealed record JudgmentQuestion(
    string Id,
    JudgmentQuestionType Type,
    string Instructions,
    IReadOnlyList<string>? Levels = null,
    IReadOnlyDictionary<string, string>? Options = null)
{
    public static JudgmentQuestion YesNo(string id, string instructions) =>
        new(id, JudgmentQuestionType.YesNo, instructions);

    public static JudgmentQuestion Score(
        string id,
        string instructions,
        IReadOnlyList<string> levels) =>
        new(id, JudgmentQuestionType.Score, instructions, Levels: levels);

    public static JudgmentQuestion Choice(
        string id,
        string instructions,
        IReadOnlyDictionary<string, string> options) =>
        new(id, JudgmentQuestionType.Choice, instructions, Options: options);
}

public sealed record JudgmentState(
    string Message,
    string Locale,
    IReadOnlyList<UnderstoodCriterion>? Previous = null);

public sealed record JudgmentRequest(JudgmentState State, IReadOnlyList<JudgmentQuestion> Questions);

public static class JudgmentPayload
{
    public static JsonObject BuildState(JudgmentState state)
    {
        var payload = new JsonObject
        {
            ["message"] = state.Message,
            ["locale"] = state.Locale,
        };
        if (state.Previous is { Count: > 0 } previous)
        {
            var understood = new JsonArray();
            foreach (var criterion in previous)
            {
                understood.Add(new JsonObject
                {
                    ["metricKey"] = criterion.MetricKey,
                    ["target"] = criterion.Target,
                });
            }

            payload["previous"] = new JsonObject { ["understood"] = understood };
        }

        return payload;
    }

    public static JsonObject BuildQuestions(IReadOnlyList<JudgmentQuestion> questions)
    {
        var payload = new JsonObject();

        foreach (var question in questions)
        {
            var node = new JsonObject
            {
                ["type"] = TypeName(question.Type),
                ["instructions"] = question.Instructions,
            };

            switch (question.Type)
            {
                case JudgmentQuestionType.YesNo:
                    break;

                case JudgmentQuestionType.Choice:
                    var options = new JsonObject();
                    foreach (var option in question.Options ?? ReadOnlyEmpty.Options)
                    {
                        options[option.Key] = option.Value;
                    }

                    node["criteria"] = options;
                    break;

                case JudgmentQuestionType.Score:
                    var levels = new JsonArray();
                    foreach (var level in question.Levels ?? ReadOnlyEmpty.Levels)
                    {
                        levels.Add(level);
                    }

                    node["criteria"] = levels;
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(questions), question.Type, null);
            }

            payload[question.Id] = node;
        }

        return payload;
    }

    private static string TypeName(JudgmentQuestionType type) => type switch
    {
        JudgmentQuestionType.YesNo => "noul",
        JudgmentQuestionType.Choice => "choice",
        JudgmentQuestionType.Score => "score",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
    };

    private static class ReadOnlyEmpty
    {
        public static readonly IReadOnlyList<string> Levels = [];

        public static readonly IReadOnlyDictionary<string, string> Options =
            new Dictionary<string, string>();
    }
}
