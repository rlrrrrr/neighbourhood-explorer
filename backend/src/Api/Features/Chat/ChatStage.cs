namespace NeighbourhoodExplorer.Api.Features.Chat;

public enum ChatStage
{
    Queued,
    Gates,
    Concepts,
    Directions,
    Adjustments,
    Scoring,
}

public static class ChatStageNames
{
    public static string ToWire(this ChatStage stage) => stage switch
    {
        ChatStage.Queued => "queued",
        ChatStage.Gates => "gates",
        ChatStage.Concepts => "concepts",
        ChatStage.Directions => "directions",
        ChatStage.Adjustments => "adjustments",
        ChatStage.Scoring => "scoring",
        _ => "unknown",
    };
}
