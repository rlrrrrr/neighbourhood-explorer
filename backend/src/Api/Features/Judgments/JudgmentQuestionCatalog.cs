namespace NeighbourhoodExplorer.Api.Features.Judgments;

public static class JudgmentQuestionCatalog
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

    public static IReadOnlyList<JudgmentQuestion> Importance(
        string locale,
        IReadOnlyList<string> metricKeys) =>
        metricKeys
            .Select(metricKey => JudgmentQuestion.Score(
                $"importance__{metricKey}",
                locale switch
                {
                    "en" => $"For this person, {MetricCatalog.Subject(metricKey, locale)}: how important when choosing a neighborhood?",
                    "tr" => $"Bu kişi için {MetricCatalog.Subject(metricKey, locale)}: mahalle seçiminde ne kadar önemli?",
                    _ => $"Pour cette personne, {MetricCatalog.Subject(metricKey, locale)} : quelle importance dans le choix d'un quartier ?",
                },
                ImportanceLevels(locale)))
            .ToList();

    public static IReadOnlyList<JudgmentQuestion> Directions(
        string locale,
        IReadOnlyList<string> metricKeys) =>
        metricKeys
            .Select(metricKey => JudgmentQuestion.Choice(
                $"direction__{metricKey}",
                locale switch
                {
                    "en" => $"Regarding {MetricCatalog.Subject(metricKey, locale)}, what does this person want?",
                    "tr" => $"{MetricCatalog.Subject(metricKey, locale)} konusunda bu kişi ne istiyor?",
                    _ => $"Concernant {MetricCatalog.Subject(metricKey, locale)}, que souhaite cette personne ?",
                },
                DirectionOptions(locale)))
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

    public static IReadOnlyList<string> ImportanceLevels(string locale) => locale switch
    {
        "en" => ["Not mentioned or unimportant", "Slightly important", "Moderately important", "Very important", "Essential"],
        "tr" => ["Belirtilmedi veya önemsiz", "Biraz önemli", "Orta derecede önemli", "Çok önemli", "Temel"],
        _ => ["Pas mentionné ou sans importance", "Un peu important", "Moyennement important", "Très important", "Essentiel"],
    };

    public static IReadOnlyList<string> ConceptLevels(string locale) => locale switch
    {
        "en" => ["Not mentioned", "A little", "Moderately", "A lot", "Essential"],
        "tr" => ["Belirtilmedi", "Biraz", "Orta", "Çok", "Temel"],
        _ => ["Pas mentionné", "Un peu", "Moyennement", "Beaucoup", "Essentiel"],
    };

    public static IReadOnlyDictionary<string, string> DirectionOptions(string locale) => locale switch
    {
        "en" => new Dictionary<string, string>
        {
            ["high"] = "Wants more or a lot",
            ["low"] = "Wants less or little",
            ["any"] = "No preference expressed",
        },
        "tr" => new Dictionary<string, string>
        {
            ["high"] = "Daha fazla veya çok ister",
            ["low"] = "Daha az veya az ister",
            ["any"] = "Tercih belirtmedi",
        },
        _ => new Dictionary<string, string>
        {
            ["high"] = "En veut plus ou beaucoup",
            ["low"] = "En veut moins ou peu",
            ["any"] = "Aucune préférence exprimée",
        },
    };

    private static IReadOnlyDictionary<string, string> AdjustmentOptions(string locale) => locale switch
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
}
