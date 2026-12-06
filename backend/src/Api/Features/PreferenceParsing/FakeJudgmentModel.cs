namespace NeighbourhoodExplorer.Api.Features.PreferenceParsing;

public sealed class FakeJudgmentModel : IJudgmentModel
{
    public Task<IReadOnlyDictionary<string, JudgmentAnswer>> JudgeAsync(
        JudgmentRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var text = TextNormalizer.Normalize(request.State.Message);
        var answers = new Dictionary<string, JudgmentAnswer>(StringComparer.Ordinal);

        foreach (var question in request.Questions)
        {
            answers[question.Id] = Answer(question, text);
        }

        return Task.FromResult<IReadOnlyDictionary<string, JudgmentAnswer>>(answers);
    }

    private static JudgmentAnswer Answer(JudgmentQuestion question, string text) => question.Id switch
    {
        "gate__is_neighborhood_request" => new YesNoAnswer(
            question.Id,
            FakeJudgmentRules.IsNeighborhoodRequest(text)),
        "gate__mentions_reference" => new YesNoAnswer(
            question.Id,
            FakeJudgmentRules.MentionsReference(text)),
        "gate__mentions_unsupported_price" => new YesNoAnswer(
            question.Id,
            FakeJudgmentRules.MentionsPrice(text)),
        "intent" => new ChoiceAnswer(
            question.Id,
            FakeJudgmentRules.Intent(text),
            Confidence: 0.85,
            Probability: 0.85),
        _ => AnswerByPrefix(question.Id, text),
    };

    private static ScoreAnswer BuildExplicitAnswer(
        string questionId,
        string metricKey,
        string text)
    {
        var score = FakeJudgmentRules.Explicit(metricKey, text);
        return new ScoreAnswer(
            questionId,
            score,
            Confidence: 0.85,
            FakeJudgmentRules.ExplicitProbabilities(score));
    }

    private static JudgmentAnswer AnswerByPrefix(string questionId, string text)
    {
        var separator = questionId.IndexOf("__", StringComparison.Ordinal);
        if (separator < 0)
        {
            throw new JudgmentModelException("invalid_response", $"Identifiant inconnu : {questionId}.");
        }

        var prefix = questionId[..separator];
        var key = questionId[(separator + 2)..];

        return prefix switch
        {
            "concept" => new ScoreAnswer(
                questionId,
                FakeJudgmentRules.ConceptScore(key, text),
                Confidence: 0.9),
            "explicit" => BuildExplicitAnswer(questionId, key, text),
            "wish" => new ChoiceAnswer(
                questionId,
                FakeJudgmentRules.Wish(key, text),
                Confidence: 0.85,
                Probability: 0.85),
            "adjustment" => new ChoiceAnswer(
                questionId,
                FakeJudgmentRules.Adjustment(key, text),
                Confidence: 0.85,
                Probability: 0.85),
            _ => throw new JudgmentModelException(
                "invalid_response",
                $"Préfixe de question inconnu : {prefix}."),
        };
    }
}

public static class FakeJudgmentRules
{
    private static readonly string[] OffTopicMarkers =
    [
        "bonjour", "salut", "hello", "hi ", "ca va", "how are you", "meteo", "weather",
        "qui es-tu", "who are you", "blague", "joke",
    ];

    private static readonly string[] ReferenceMarkers =
    [
        "comme ", "similaire", "semblable", "ressemble", "like ", "similar", "same as",
    ];

    private static readonly string[] PriceMarkers =
    [
        "prix", "loyer", "budget", "cher", "chere", "abordable", "cheap", "rent", "price",
        "affordable", "expensive",
    ];

    private static readonly string[] NegationMarkers =
    [
        "sans ", "pas de ", "peu de ", "moins de ", "loin de ", "loin des ", "aucun",
        "without ", "no ", "few ", "fewer ", "less ", "not ",
    ];

    private static readonly string[] StrengthMarkers =
    [
        "beaucoup", "plein", "plus de ", "tres ", "bien ", "super", "surtout", "vraiment",
        "many ", "lots", "more ", "very ", "really",
    ];

    private static readonly string[] DismissiveMarkers =
    [
        "je m en fiche", "peu importe", "pas important", "indifferent", "don t care",
        "not important", "no preference",
    ];

    private static readonly string[] DismissiveResultsMarkers =
    [
        "ca ne correspond pas", "pas ca", "ce n est pas ca", "does not match", "not what i want",
    ];

    private static readonly string[] RefinementMarkers =
    [
        "plus ", "moins ", "aussi ", "surtout", "more ", "less ", "also ", "instead",
    ];

    private static readonly Dictionary<string, string[]> MetricKeywords = new(StringComparer.Ordinal)
    {
        ["cafes_density"] = ["cafe", "cafes", "coffee", "cafeteria"],
        ["culture"] = ["culture", "musee", "musees", "theatre", "galerie", "cinema", "culturel"],
        ["education_accessibility"] = ["ecole", "ecoles", "education", "scolaire", "school", "schools"],
        ["greenery"] = ["verdure", "parc", "parcs", "vert", "arbre", "green", "park", "parks", "nature"],
        ["healthcare_accessibility"] = ["sante", "hopital", "hopitaux", "clinique", "medecin", "health", "hospital", "clinic"],
        ["land_use_diversity"] = ["commerce", "commerces", "magasin", "magasins", "diversite", "shops", "stores", "diversity"],
        ["nightlife"] = ["nuit", "nocturne", "bar", "bars", "boite", "nightlife", "night"],
        ["population_density"] = ["densite", "dense", "population", "peuple", "density", "crowded"],
        ["restaurant_density"] = ["restaurant", "restaurants", "resto", "restos", "manger", "food"],
        ["transport_accessibility"] = ["metro", "transport", "transports", "bus", "tram", "tramway", "gare", "train", "transit"],
        ["walkability"] = ["marche", "pieton", "pietons", "walkable", "walking", "pedestrian"],
        ["housing_price_per_m2"] = ["prix de vente", "prix au m2", "prix au m²", "m2", "m²", "price per m2", "price per m²", "sale price", "housing_price_per_m2"],
    };

    private static readonly Dictionary<string, string[]> ConceptKeywords = new(StringComparer.Ordinal)
    {
        ["calm"] = ["calme", "tranquille", "silencieux", "paisible", "quiet", "calm", "peaceful", "serene"],
        ["lively"] = ["anime", "vivant", "branche", "festif", "lively", "buzzing", "vibrant"],
        ["family"] = ["famille", "familial", "enfant", "enfants", "family", "kids"],
        ["student"] = ["etudiant", "etudiants", "universite", "campus", "student", "students"],
        ["everyday"] = ["quotidien", "courses", "pratique", "everyday", "errands", "convenient"],
    };

    public static double IsNeighborhoodRequest(string text)
    {
        var hasNeighborhood = text.Contains("quartier", StringComparison.Ordinal)
            || text.Contains("neighborhood", StringComparison.Ordinal)
            || MetricKeywords.Values.Any(keywords => ContainsAny(text, keywords))
            || ConceptKeywords.Values.Any(keywords => ContainsAny(text, keywords));

        if (hasNeighborhood)
        {
            return 0.92;
        }

        var hasOffTopic = OffTopicMarkers.Any(marker => text.Contains(marker, StringComparison.Ordinal));
        return hasOffTopic || text.Length < 10 ? 0.08 : 0.85;
    }

    public static double MentionsReference(string text) =>
        ReferenceMarkers.Any(marker => text.Contains(marker, StringComparison.Ordinal)) ? 0.92 : 0.1;

    public static double MentionsPrice(string text) =>
        PriceMarkers.Any(marker => text.Contains(marker, StringComparison.Ordinal)) ? 0.9 : 0.1;

    public static double ConceptScore(string conceptKey, string text) =>
        ConceptKeywords.TryGetValue(conceptKey, out var keywords) && ContainsAny(text, keywords)
            ? 3.4
            : 0.2;

    public static double Explicit(string metricKey, string text)
    {
        if (!MetricKeywords.TryGetValue(metricKey, out var keywords))
        {
            return 0;
        }

        var index = FirstIndexOf(text, keywords);
        if (index < 0)
        {
            return 0;
        }

        if (HasMarkerNear(text, index, DismissiveMarkers, window: 40))
        {
            return 0.4;
        }

        return HasMarkerNear(text, index, StrengthMarkers, window: 24) ? 2.8 : 2.1;
    }

    public static IReadOnlyDictionary<int, double> ExplicitProbabilities(double score) =>
        score switch
        {
            0 => new Dictionary<int, double> { [0] = 0.95, [1] = 0.03, [2] = 0.01, [3] = 0.01 },
            < 1 => new Dictionary<int, double> { [0] = 0.75, [1] = 0.20, [2] = 0.04, [3] = 0.01 },
            < 2.5 => new Dictionary<int, double> { [0] = 0.03, [1] = 0.10, [2] = 0.75, [3] = 0.12 },
            _ => new Dictionary<int, double> { [0] = 0.01, [1] = 0.04, [2] = 0.15, [3] = 0.80 },
        };

    public static string Wish(string metricKey, string text)
    {
        if (!MetricKeywords.TryGetValue(metricKey, out var keywords))
        {
            return "find";
        }

        var index = FirstIndexOf(text, keywords);
        if (index < 0)
        {
            return "find";
        }

        return HasMarkerNear(text, index, NegationMarkers, window: 20) ? "avoid" : "find";
    }

    public static string Intent(string text)
    {
        if (DismissiveResultsMarkers.Any(marker => text.Contains(marker, StringComparison.Ordinal)))
        {
            return "not_matching";
        }

        if (OffTopicMarkers.Any(marker => text.Contains(marker, StringComparison.Ordinal)))
        {
            return "other";
        }

        return RefinementMarkers.Any(marker => text.Contains(marker, StringComparison.Ordinal))
            ? "refine"
            : "new_search";
    }

    public static string Adjustment(string metricKey, string text)
    {
        if (!MetricKeywords.TryGetValue(metricKey, out var keywords))
        {
            return "same";
        }

        var index = FirstIndexOf(text, keywords);
        if (index < 0)
        {
            return "same";
        }

        if (HasMarkerNear(text, index, ["moins ", "less "], window: 20))
        {
            return "less";
        }

        return HasMarkerNear(text, index, ["plus ", "more "], window: 20) ? "more" : "same";
    }

    private static bool ContainsAny(string text, IReadOnlyList<string> keywords) =>
        keywords.Any(keyword => text.Contains(keyword, StringComparison.Ordinal));

    private static int FirstIndexOf(string text, IReadOnlyList<string> keywords)
    {
        var best = -1;
        foreach (var keyword in keywords)
        {
            var index = text.IndexOf(keyword, StringComparison.Ordinal);
            if (index >= 0 && (best < 0 || index < best))
            {
                best = index;
            }
        }

        return best;
    }

    private static bool HasMarkerNear(
        string text,
        int index,
        IReadOnlyList<string> markers,
        int window)
    {
        var start = Math.Max(0, index - window);
        var before = text[start..index];
        return markers.Any(marker => before.Contains(marker, StringComparison.Ordinal));
    }
}
