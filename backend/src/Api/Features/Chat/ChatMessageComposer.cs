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
        return locale switch
        {
            "en" => $"I understood: {joined}.",
            "tr" => $"Anladım: {joined}.",
            _ => $"J'ai compris : {joined}.",
        };
    }

    public static string ForNoMatches(string locale) => locale switch
    {
        "en" => "No neighborhood could be scored with these criteria yet.",
        "tr" => "Bu ölçütlerle henüz bir mahalle puanlanamadı.",
        _ => "Aucun quartier n'a pu être classé avec ces critères pour l'instant.",
    };

    public static string ForSuggestion(string locale, string suggestionMessage, int matchCount) =>
        locale switch
        {
            "en" => $"I understood: {suggestionMessage}. {matchCount} neighborhoods ranked.",
            "tr" => $"Anladım: {suggestionMessage}. {matchCount} mahalle sıralandı.",
            _ => $"J'ai compris : {suggestionMessage}. {matchCount} quartiers classés.",
        };

    public static string ForDirectPlace(string locale, string name) => locale switch
    {
        "en" => $"I open {name} on the map.",
        "tr" => $"{name} haritada açılıyor.",
        _ => $"J'ouvre {name} sur la carte.",
    };

    public static string ForDistrictReference(string locale, string name) => locale switch
    {
        "en" => $"Compared with the average of {name}'s neighborhoods.",
        "tr" => $"{name} mahallelerinin ortalamasına göre.",
        _ => $"Comparaison avec la moyenne des mahalles de {name}.",
    };

    public static string ForAsk(string locale, string code) => code switch
    {
        "not_matching" => locale switch
        {
            "en" => "Tell me what to change: more green, fewer cafés, better transport?",
            "tr" => "Neyin değişmesini istediğini söyle: daha fazla yeşil, daha az kafe, daha iyi ulaşım?",
            _ => "Dis-moi ce qu'il faut changer : plus de verdure, moins de cafés, de meilleurs transports ?",
        },
        "reference_not_found" => locale switch
        {
            "en" => "I cannot find that place in this city. Try another name, or describe what you want.",
            "tr" => "Bu şehirde bu yeri bulamıyorum. Başka bir ad dene ya da ne istediğini anlat.",
            _ => "Je ne trouve pas ce lieu dans cette ville. Essaie un autre nom, ou décris ce que tu cherches.",
        },
        _ => locale switch
        {
            "en" => "I need one clarification before ranking neighborhoods.",
            "tr" => "Mahalleleri sıralamadan önce bir açıklamaya ihtiyacım var.",
            _ => "J'ai besoin d'une précision avant de classer les quartiers.",
        },
    };

    public static string NoCriteria(string locale) => locale switch
    {
        "en" => "I did not find a clear criterion. Mention the atmosphere, shops, greenery or transport.",
        "tr" => "Net bir ölçüt bulamadım. Atmosfer, dükkânlar, yeşillik veya ulaşım belirt.",
        _ => "Je n'ai pas trouvé de critère assez clair. Précise l'ambiance, les commerces, la verdure ou les transports.",
    };

    public static string ForError(string locale, string code) => code switch
    {
        "not_a_neighborhood_request" => locale switch
        {
            "en" => "This message does not describe a neighborhood where you would like to live.",
            "tr" => "Bu mesaj yaşamak istediğin bir mahalleyi anlatmıyor.",
            _ => "Ce message ne décrit pas un quartier où tu aimerais vivre.",
        },
        _ => locale switch
        {
            "en" => "The analysis could not complete.",
            "tr" => "Analiz tamamlanamadı.",
            _ => "L'analyse n'a pas pu aboutir.",
        },
    };

    private static string PreferenceLabel(MatchPreference preference, string locale) =>
        preference.Target == MatchTarget.Low
            ? locale switch
            {
                "en" => $"little {MetricCatalog.Subject(preference.MetricKey, locale)}",
                "tr" => $"az {MetricCatalog.Subject(preference.MetricKey, locale)}",
                _ => $"peu de {MetricCatalog.Subject(preference.MetricKey, locale)}",
            }
            : MetricCatalog.Subject(preference.MetricKey, locale);

    private static string ConceptLabel(string conceptKey, string locale) =>
        ConceptCatalog.Find(conceptKey)?.Label(locale) ?? conceptKey;
}
