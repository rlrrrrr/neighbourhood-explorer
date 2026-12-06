using NeighbourhoodExplorer.Api.Features.Matching;
using NeighbourhoodExplorer.Api.Features.PreferenceParsing;

namespace NeighbourhoodExplorer.Api.Features.Chat;

public static class ChatMessageComposer
{
    public static string ForMatches(
        string locale,
        IReadOnlyList<MatchPreference> preferences,
        IReadOnlyList<string> approximatedConcepts)
    {
        var parts = new List<string>();
        parts.AddRange(approximatedConcepts.Select(conceptKey => ConceptLabel(conceptKey, locale)));
        parts.AddRange(preferences
            .Where(preference => preference.Source != "concept")
            .Select(preference => PreferenceLabel(preference, locale)));

        if (parts.Count == 0)
        {
            return NoCriteria(locale);
        }

        var joined = string.Join(", ", parts.Distinct(StringComparer.Ordinal));
        return Pick(
            locale,
            $"J'ai compris : {joined}.",
            $"I understood: {joined}.",
            $"Anladım: {joined}.");
    }

    public static string ForNoMatches(string locale) => Pick(
        locale,
        "Aucun quartier n'a pu être classé avec ces critères pour l'instant.",
        "No neighborhood could be scored with these criteria yet.",
        "Bu ölçütlerle henüz bir mahalle puanlanamadı.");

    public static string ForSuggestion(string locale, string suggestionMessage, int matchCount) => Pick(
        locale,
        $"J'ai compris : {suggestionMessage}. {matchCount} quartiers classés.",
        $"I understood: {suggestionMessage}. {matchCount} neighborhoods ranked.",
        $"Anladım: {suggestionMessage}. {matchCount} mahalle sıralandı.");

    public static string ForDirectPlace(string locale, string name) => Pick(
        locale,
        $"J'ouvre {name} sur la carte.",
        $"I open {name} on the map.",
        $"{name} haritada açılıyor.");

    public static string ForDistrictReference(string locale, string name) => Pick(
        locale,
        $"Comparaison avec la moyenne des mahalles de {name}.",
        $"Compared with the average of {name}'s neighborhoods.",
        $"{name} mahallelerinin ortalamasına göre.");

    public static string ForAsk(string locale, string code) => code switch
    {
        "not_matching" => Pick(
            locale,
            "Dis-moi ce qu'il faut changer : plus de verdure, moins de cafés, de meilleurs transports ?",
            "Tell me what to change: more green, fewer cafés, better transport?",
            "Neyin değişmesini istediğini söyle: daha fazla yeşil, daha az kafe, daha iyi ulaşım?"),
        "reference_not_found" => Pick(
            locale,
            "Je ne trouve pas ce lieu dans cette ville. Essaie un autre nom, ou décris ce que tu cherches.",
            "I cannot find that place in this city. Try another name, or describe what you want.",
            "Bu şehirde bu yeri bulamıyorum. Başka bir ad dene ya da ne istediğini anlat."),
        _ => Pick(
            locale,
            "J'ai besoin d'une précision avant de classer les quartiers.",
            "I need one clarification before ranking neighborhoods.",
            "Mahalleleri sıralamadan önce bir açıklamaya ihtiyacım var."),
    };

    public static string NoCriteria(string locale) => Pick(
        locale,
        "Je n'ai pas trouvé de critère assez clair. Précise l'ambiance, les commerces, la verdure ou les transports.",
        "I did not find a clear criterion. Mention the atmosphere, shops, greenery or transport.",
        "Net bir ölçüt bulamadım. Atmosfer, dükkânlar, yeşillik veya ulaşım belirt.");

    private static string PreferenceLabel(MatchPreference preference, string locale) =>
        preference.Target == MatchTarget.Low
            ? Pick(
                locale,
                $"peu de {MetricCatalog.Subject(preference.MetricKey, locale)}",
                $"little {MetricCatalog.Subject(preference.MetricKey, locale)}",
                $"az {MetricCatalog.Subject(preference.MetricKey, locale)}")
            : MetricCatalog.Subject(preference.MetricKey, locale);

    private static string ConceptLabel(string conceptKey, string locale) =>
        ConceptCatalog.Find(conceptKey)?.Label(locale) ?? conceptKey;

    private static string Pick(string locale, string french, string english, string turkish) =>
        locale switch
        {
            "en" => english,
            "tr" => turkish,
            _ => french,
        };
}
