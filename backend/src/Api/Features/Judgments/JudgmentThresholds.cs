namespace NeighbourhoodExplorer.Api.Features.Judgments;

public static class JudgmentThresholds
{
    public const string MethodVersion = "preferences-v3";

    public const double RejectRequestAt = 0.30;

    public const double ReferenceCertain = 0.70;

    public const double ReferencePossible = 0.30;

    public const double UnsupportedTopic = 0.50;

    public const double MinimumImportance = 0.20;

    public const double CertainDirection = 0.70;

    public const double DefaultPolarityMinimumWeight = 0.50;

    public const double ActiveConcept = 0.40;

    public const int MaxCriteria = 8;

    public const int MaxMatches = 10;

    public const int MaxJudgmentQuestions = 17;
}
