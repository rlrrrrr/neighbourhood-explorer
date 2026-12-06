using NeighbourhoodExplorer.Api.Features.Matching;

namespace NeighbourhoodExplorer.Api.Features.PreferenceParsing;

public sealed record SuggestionDefinition(
    string Key,
    string MessageFr,
    string MessageEn,
    string MessageTr,
    IReadOnlyList<MatchPreference> Preferences,
    IReadOnlyList<string> ApproximatedConcepts)
{
    public string Message(string locale) => locale switch
    {
        "en" => MessageEn,
        "tr" => MessageTr,
        _ => MessageFr,
    };
}

public static class SuggestionCatalog
{
    public static IReadOnlyList<SuggestionDefinition> All { get; } =
    [
        new(
            "calm",
            "Un quartier calme avec de la verdure et des cafés",
            "A calm neighborhood with greenery and cafés",
            "Yeşillikli ve kafeli sakin bir mahalle",
            ConceptCatalog.Find("calm")!.Effects
                .Select(effect => new MatchPreference(
                    effect.MetricKey,
                    effect.Coefficient,
                    effect.Target,
                    Source: "suggestion"))
                .ToList(),
            ["calm"]),
        new(
            "cafes",
            "Un quartier animé avec beaucoup de cafés et de restaurants",
            "A lively neighborhood with plenty of cafés and restaurants",
            "Bol kafe ve restoranlı hareketli bir mahalle",
            [new MatchPreference("cafes_density", 1, MatchTarget.High, Source: "suggestion")],
            []),
        new(
            "metro",
            "Un quartier bien desservi par les transports, près du métro",
            "A neighborhood well served by public transport, close to the metro",
            "Toplu taşımaya yakın, metrobüse yakın bir mahalle",
            [new MatchPreference("transport_accessibility", 1, MatchTarget.High, Source: "suggestion")],
            []),
    ];

    public static SuggestionDefinition? Find(string? key) =>
        key is null
            ? null
            : All.FirstOrDefault(suggestion =>
                string.Equals(suggestion.Key, key.Trim(), StringComparison.OrdinalIgnoreCase));
}
