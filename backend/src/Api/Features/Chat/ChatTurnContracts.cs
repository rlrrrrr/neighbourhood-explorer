using System.Text.Json;
using System.Text.Json.Serialization;
using NeighbourhoodExplorer.Api.Features.PreferenceParsing;

namespace NeighbourhoodExplorer.Api.Features.Chat;

public sealed record ChatTurnRequest(
    string? SessionId,
    string? Text,
    string? Locale,
    ChatMapContext? MapContext,
    string? ClientRequestId,
    string? SuggestionKey);

public sealed class ChatMapContext
{
    public int? CityId { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Additional { get; init; }
}

public sealed record ChatTurnInput(
    string SessionId,
    string Text,
    string Locale,
    int CityId,
    string? ClientRequestId,
    string? SuggestionKey);

public sealed record ChatTurnAcceptedResponse(string JobId, string Status, int QueuePosition);

public sealed record ChatTurnOutcome(
    ChatTurnResult Result,
    IReadOnlyList<UnderstoodCriterion> Understood);

public sealed record ChatTurnResult(
    string Message,
    IReadOnlyList<ChatAction> Actions,
    IReadOnlyList<ChatMatch> Matches,
    ChatReference? Reference,
    ChatCoverage Coverage,
    string MethodVersion);

public sealed record ChatMatch(
    long NeighborhoodId,
    string Name,
    string DistrictName,
    int MatchPercent,
    bool IsPartial,
    IReadOnlyList<ChatReason> Reasons,
    IReadOnlyList<ChatReason> Limits);

public sealed record ChatReason(string MetricKey, string Effect);

public sealed record ChatReference(
    long? NeighborhoodId,
    string Name,
    string? DistrictName,
    string Level,
    string Profile);

public sealed record ChatCoverage(
    IReadOnlyList<string> Approximated,
    IReadOnlyList<ChatClarification> Uncertain,
    IReadOnlyList<string> Conflicts,
    IReadOnlyList<ChatNotCovered> NotCovered);

public sealed record ChatClarification(string MetricKey);

public sealed record ChatNotCovered(string Topic);

public sealed record ChatAction(
    string Type,
    string Code,
    IReadOnlyList<ChatActionOption> Options,
    IReadOnlyList<string> MetricKeys)
{
    public const string AskType = "ask";

    public const string ShowMatchesType = "showMatches";

    public const string OpenCardType = "openCard";

    public const string FitBoundsType = "fitBounds";

    public static ChatAction Ask(
        string code,
        IReadOnlyList<ChatActionOption>? options = null,
        IReadOnlyList<string>? metricKeys = null) =>
        new(AskType, code, options ?? [], metricKeys ?? []);

    public static ChatAction ShowMatches() =>
        new(ShowMatchesType, "", [], []);

    public static ChatAction OpenCard(ChatActionOption option) =>
        new(OpenCardType, "", [option], []);

    public static ChatAction FitBounds(IReadOnlyList<ChatActionOption> options) =>
        new(FitBoundsType, "", options, []);
}

public sealed record ChatActionOption(
    long Id,
    string Name,
    string? DistrictName,
    string Level);

public sealed record AiJobResponse(
    string JobId,
    string Status,
    string? Stage,
    int QueuePosition,
    ChatTurnResult? Result,
    AiJobErrorResponse? Error);

public sealed record AiJobErrorResponse(string Code, string Detail);

public sealed class ChatPipelineException(string code, string detail) : Exception(detail)
{
    public string Code { get; } = code;
}
