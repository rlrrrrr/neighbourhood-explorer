namespace NeighbourhoodExplorer.Api.Features.PreferenceParsing;

public static class PreferenceQuestionCatalog
{
    public static IReadOnlyList<JudgmentQuestion> Gates(string locale) =>
    [
        JudgmentQuestion.YesNo(
            "gate__is_neighborhood_request",
            locale switch
            {
                "en" => "Does this message describe the kind of neighborhood this person would like to live in?",
                "tr" => "Bu mesaj, bu kişinin yaşamak istediği mahalle türünü mü anlatıyor?",
                _ => "Ce message décrit-il le type de quartier où cette personne aimerait vivre ?",
            }),
        JudgmentQuestion.YesNo(
            "gate__mentions_reference",
            locale switch
            {
                "en" => "Is this person asking for a neighborhood similar to a specific place mentioned in the message?",
                "tr" => "Bu kişi, mesajda adı geçen belirli bir yere benzer bir mahalle mi istiyor?",
                _ => "Cette personne demande-t-elle un quartier semblable à un lieu précis cité dans le message ?",
            }),
        JudgmentQuestion.YesNo(
            "gate__mentions_unsupported_price",
            locale switch
            {
                "en" => "Does this person talk about price, rent or budget in the message?",
                "tr" => "Bu kişi mesajda fiyat, kira veya bütçeden bahsediyor mu?",
                _ => "Cette personne parle-t-elle de prix, de loyer ou de budget dans le message ?",
            }),
    ];

    public static JudgmentQuestion Intent(string locale) =>
        JudgmentQuestion.Choice(
            "intent",
            locale switch
            {
                "en" => "What is this person doing with the message, given what was understood in the previous turn?",
                "tr" => "Önceki turda anlaşılanlara göre bu kişi mesajla ne yapıyor?",
                _ => "Que fait cette personne avec ce message, au regard de ce qui a été compris au tour précédent ?",
            },
            IntentOptions(locale));

    public static IReadOnlyList<JudgmentQuestion> Concepts(string locale) =>
        ConceptCatalog.All
            .Select(concept => JudgmentQuestion.Score(
                $"concept__{concept.Id}",
                locale switch
                {
                    "en" => $"Does this person want a {concept.LabelEn} neighborhood?",
                    "tr" => $"Bu kişi {concept.LabelTr} bir mahalle mi istiyor?",
                    _ => $"Cette personne veut-elle un quartier {concept.LabelFr} ?",
                },
                ConceptLevels(locale)))
            .ToList();

    public static IReadOnlyList<JudgmentQuestion> Explicit(
        string locale,
        IReadOnlyList<string> metricKeys) =>
        metricKeys
            .Select(metricKey => JudgmentQuestion.Score(
                $"explicit__{metricKey}",
                locale switch
                {
                    "en" => $"How explicitly does this message ask for something about {MetricCatalog.Subject(metricKey, locale)}? Anything merely implied does not count.",
                    "tr" => $"Bu mesaj {MetricCatalog.Subject(metricKey, locale)} konusunda ne kadar açık bir şey istiyor? Yalnızca ima edilen sayılmaz.",
                    _ => $"Dans quelle mesure ce message demande-t-il explicitement quelque chose sur {MetricCatalog.Subject(metricKey, locale)} ? Ce qui est seulement sous-entendu ne compte pas.",
                },
                ExplicitLevels(locale)))
            .ToList();

    public static IReadOnlyList<JudgmentQuestion> Wishes(
        string locale,
        IReadOnlyList<string> metricKeys) =>
        metricKeys
            .Select(metricKey => JudgmentQuestion.Choice(
                $"wish__{metricKey}",
                locale switch
                {
                    "en" => $"Regarding {MetricCatalog.Subject(metricKey, locale)}, what does this person ask for?",
                    "tr" => $"{MetricCatalog.Subject(metricKey, locale)} konusunda bu kişi ne istiyor?",
                    _ => $"Concernant {MetricCatalog.Subject(metricKey, locale)}, que demande cette personne ?",
                },
                WishOptions(locale)))
            .ToList();

    public static IReadOnlyList<JudgmentQuestion> Adjustments(
        string locale,
        IReadOnlyList<string> metricKeys) =>
        metricKeys
            .Select(metricKey => JudgmentQuestion.Choice(
                $"adjustment__{metricKey}",
                locale switch
                {
                    "en" => $"Compared with the place in the message, what does this person want regarding {MetricCatalog.Subject(metricKey, locale)}?",
                    "tr" => $"Mesajdaki yere kıyasla bu kişi {MetricCatalog.Subject(metricKey, locale)} konusunda ne istiyor?",
                    _ => $"Par rapport à l'endroit cité dans le message, que souhaite cette personne concernant {MetricCatalog.Subject(metricKey, locale)} ?",
                },
                AdjustmentOptions(locale)))
            .ToList();

    public static IReadOnlyList<string> ExplicitLevels(string locale) => locale switch
    {
        "en" => ["Nothing explicit on this subject", "Mentioned in passing", "Clear wish", "Strong requirement"],
        "tr" => ["Bu konuda açık bir şey yok", "Kısaca belirtilmiş", "Açık bir istek", "Güçlü bir gereklilik"],
        _ => ["Rien d'explicite sur ce sujet", "Mentionné en passant", "Souhait clair", "Exigence forte"],
    };

    public static IReadOnlyList<string> ConceptLevels(string locale) => locale switch
    {
        "en" => ["Not mentioned", "A little", "Moderately", "A lot", "Essential"],
        "tr" => ["Belirtilmedi", "Biraz", "Orta", "Çok", "Temel"],
        _ => ["Pas mentionné", "Un peu", "Moyennement", "Beaucoup", "Essentiel"],
    };

    public static IReadOnlyDictionary<string, string> WishOptions(string locale) => locale switch
    {
        "en" => new Dictionary<string, string>
        {
            ["find"] = "Wants to find it in the neighborhood",
            ["avoid"] = "Wants to avoid it",
        },
        "tr" => new Dictionary<string, string>
        {
            ["find"] = "Mahallede bulmak istiyor",
            ["avoid"] = "Kaçınmak istiyor",
        },
        _ => new Dictionary<string, string>
        {
            ["find"] = "Veut en trouver dans le quartier",
            ["avoid"] = "Veut en éviter",
        },
    };

    public static IReadOnlyDictionary<string, string> AdjustmentOptions(string locale) => locale switch
    {
        "en" => new Dictionary<string, string>
        {
            ["more"] = "Wants more than the reference",
            ["less"] = "Wants less than the reference",
            ["same"] = "Same as the reference",
        },
        "tr" => new Dictionary<string, string>
        {
            ["more"] = "Referanstan daha fazla ister",
            ["less"] = "Referanstan daha az ister",
            ["same"] = "Referansla aynı",
        },
        _ => new Dictionary<string, string>
        {
            ["more"] = "En veut plus que la référence",
            ["less"] = "En veut moins que la référence",
            ["same"] = "Comme la référence",
        },
    };

    public static IReadOnlyDictionary<string, string> IntentOptions(string locale) => locale switch
    {
        "en" => new Dictionary<string, string>
        {
            ["new_search"] = "Starts a new search",
            ["refine"] = "Refines the previous search",
            ["not_matching"] = "Says the results do not match",
            ["other"] = "Does something unrelated",
        },
        "tr" => new Dictionary<string, string>
        {
            ["new_search"] = "Yeni bir arama başlatıyor",
            ["refine"] = "Önceki aramayı iyileştiriyor",
            ["not_matching"] = "Sonuçların uymadığını söylüyor",
            ["other"] = "Alakasız bir şey yapıyor",
        },
        _ => new Dictionary<string, string>
        {
            ["new_search"] = "Commence une nouvelle recherche",
            ["refine"] = "Affine la recherche précédente",
            ["not_matching"] = "Dit que les résultats ne correspondent pas",
            ["other"] = "Fait autre chose",
        },
    };
}
