namespace NeighbourhoodExplorer.Api.Features.Chat;

public sealed record ChatTurnRequest(int? CityId, string? Message, string? Locale);

public sealed record ChatTurnInput(int CityId, string Message, string Locale);

public sealed record ChatTurnAcceptedResponse(string JobId, string Status);

public sealed record ChatTurnResult(
    IReadOnlyList<ChatMatch> Matches,
    ChatReference? Reference,
    ChatCoverage Coverage,
    IReadOnlyList<ChatAction> Actions,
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
    long NeighborhoodId,
    string Name,
    string DistrictName,
    string Profile);

public sealed record ChatCoverage(
    IReadOnlyList<string> Approximated,
    IReadOnlyList<ChatClarification> Uncertain,
    IReadOnlyList<string> Conflicts,
    IReadOnlyList<string> NotCovered);

public sealed record ChatClarification(string MetricKey);

public sealed record ChatAction(
    string Type,
    string Code,
    IReadOnlyList<ChatActionOption> Options,
    IReadOnlyList<string> MetricKeys)
{
    public const string AskType = "ask";

    public const string OpenType = "open";

    public const string NoticeType = "notice";

    public static ChatAction Ask(
        string code,
        IReadOnlyList<ChatActionOption>? options = null,
        IReadOnlyList<string>? metricKeys = null) =>
        new(AskType, code, options ?? [], metricKeys ?? []);

    public static ChatAction Open(ChatActionOption option) =>
        new(OpenType, "neighborhood", [option], []);

    public static ChatAction Notice(string code) =>
        new(NoticeType, code, [], []);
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
    ChatTurnResult? Result,
    AiJobErrorResponse? Error);

public sealed record AiJobErrorResponse(string Code, string Detail);

public sealed class ChatPipelineException(string code, string detail) : Exception(detail)
{
    public string Code { get; } = code;
}
