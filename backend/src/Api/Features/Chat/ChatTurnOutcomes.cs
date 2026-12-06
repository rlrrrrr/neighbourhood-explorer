using NeighbourhoodExplorer.Api.Features.Geography;
using NeighbourhoodExplorer.Api.Features.Matching;
using NeighbourhoodExplorer.Api.Features.PreferenceParsing;

namespace NeighbourhoodExplorer.Api.Features.Chat;

internal static class ChatTurnOutcomes
{
    private static readonly ChatCoverage EmptyCoverage = new([], [], [], []);

    public static ChatTurnOutcome DirectPlace(string locale, ChatPlace place) =>
        new(
            new ChatTurnResult(
                ChatMessageComposer.ForDirectPlace(locale, place.Name),
                [ChatAction.OpenCard(ToActionOption(place))],
                [],
                null,
                EmptyCoverage,
                PreferenceThresholds.MethodVersion),
            []);

    public static ChatTurnOutcome FitDistrict(string locale, ChatPlace district) =>
        new(
            new ChatTurnResult(
                ChatMessageComposer.ForDirectPlace(locale, district.Name),
                [ChatAction.FitBounds([ToActionOption(district)])],
                [],
                null,
                EmptyCoverage,
                PreferenceThresholds.MethodVersion),
            []);

    public static ChatTurnOutcome Ask(
        string locale,
        string code,
        IReadOnlyList<ChatActionOption> options) =>
        new(
            new ChatTurnResult(
                ChatMessageComposer.ForAsk(locale, code),
                [ChatAction.Ask(code, options)],
                [],
                null,
                EmptyCoverage,
                PreferenceThresholds.MethodVersion),
            []);

    public static ChatActionOption ToActionOption(ChatPlace place) =>
        new(place.Id, place.Name, place.DistrictName, place.Level);

    public static ChatMatch? ToMatch(
        NeighborhoodScoreResult result,
        ChatPlaces places)
    {
        var place = places.FindNeighborhood(result.NeighborhoodId);
        if (place is null)
        {
            return null;
        }

        return new ChatMatch(
            place.Id,
            place.Name,
            place.DistrictName ?? "",
            (int)Math.Round(result.Score * 100, MidpointRounding.AwayFromZero),
            result.IsPartial,
            result.Strengths
                .Select(metricKey => new ChatReason(metricKey, "positive"))
                .ToList(),
            result.Weaknesses
                .Select(metricKey => new ChatReason(metricKey, "negative"))
                .ToList());
    }

    public static IReadOnlyList<ChatAction> BuildActions(
        PreferenceInterpretationResult read,
        IReadOnlyList<MatchPreference> preferences,
        IReadOnlyList<ChatMatch> matches,
        string? intent)
    {
        var actions = new List<ChatAction>();

        if (matches.Count > 0)
        {
            actions.Add(ChatAction.ShowMatches());
        }

        if (read.UncertainMetrics.Count > 0)
        {
            actions.Add(ChatAction.Ask("direction_uncertain", metricKeys: read.UncertainMetrics));
        }

        if (read.MentionsUnsupportedPrice)
        {
            actions.Add(ChatAction.Ask("unsupported_price"));
        }

        if (intent == "not_matching")
        {
            actions.Add(ChatAction.Ask("not_matching"));
        }

        if (preferences.Count == 0 || matches.Count == 0)
        {
            actions.Add(ChatAction.Ask("clarify"));
        }

        return actions;
    }

    public static IReadOnlyList<UnderstoodCriterion> Understood(
        IReadOnlyList<MatchPreference> preferences) =>
        preferences
            .Where(preference => preference.Target != MatchTarget.Any)
            .GroupBy(preference => preference.MetricKey, StringComparer.Ordinal)
            .Select(group => new UnderstoodCriterion(
                group.Key,
                UnderstoodCriterion.WireTarget(group.First().Target)))
            .OrderBy(criterion => criterion.MetricKey, StringComparer.Ordinal)
            .ToList();
}
