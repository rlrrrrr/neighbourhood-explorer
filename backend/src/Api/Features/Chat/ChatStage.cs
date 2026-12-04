namespace NeighbourhoodExplorer.Api.Features.Chat;

public enum ChatStage
{
    Queued,
    Gates,
    Understanding,
    Wish,
    Matching,
}

public static class ChatStageNames
{
    public static string ToWire(this ChatStage stage) => stage switch
    {
        ChatStage.Queued => "queued",
        ChatStage.Gates => "gates",
        ChatStage.Understanding => "understanding",
        ChatStage.Wish => "wish",
        ChatStage.Matching => "matching",
        _ => "unknown",
    };
}
