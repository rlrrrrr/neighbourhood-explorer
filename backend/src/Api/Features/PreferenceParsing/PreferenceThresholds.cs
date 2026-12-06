namespace NeighbourhoodExplorer.Api.Features.PreferenceParsing;

public static class PreferenceThresholds
{
    public const string MethodVersion = "preferences-v5";

    public const double RejectRequestAt = 0.30;

    public const double ReferenceCertain = 0.70;

    public const double ReferencePossible = 0.30;

    public const double ReferenceAdjustment = 0.50;

    public const double UnsupportedTopic = 0.50;

    public const double ExplicitGate = 0.70;

    public const double MinimumExplicitWeight = 0.20;

    public const double CertainWish = 0.70;

    public const double ActiveConcept = 0.40;

    public const int MaxCriteria = 8;

    public const int MaxMatches = 10;

    public const int MaxQuestionsPerRequest = 20;
}
