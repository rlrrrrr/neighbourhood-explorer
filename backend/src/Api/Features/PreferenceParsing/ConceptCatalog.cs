using NeighbourhoodExplorer.Api.Features.Matching;

namespace NeighbourhoodExplorer.Api.Features.PreferenceParsing;

public sealed record ConceptEffect(string MetricKey, MatchTarget Target, double Coefficient);

public sealed record ConceptDefinition(
    string Id,
    string LabelFr,
    string LabelEn,
    string LabelTr,
    IReadOnlyList<ConceptEffect> Effects)
{
    public string Label(string locale) => locale switch
    {
        "en" => LabelEn,
        "tr" => LabelTr,
        _ => LabelFr,
    };
}

public static class ConceptCatalog
{
    public static IReadOnlyList<ConceptDefinition> All { get; } =
    [
        new(
            "calm",
            "calme",
            "calm",
            "sakin",
            [
                new("population_density", MatchTarget.Low, 0.5),
                new("greenery", MatchTarget.High, 0.3),
                new("restaurant_density", MatchTarget.Low, 0.2),
            ]),
        new(
            "lively",
            "animé",
            "lively",
            "canlı",
            [
                new("nightlife", MatchTarget.High, 0.4),
                new("restaurant_density", MatchTarget.High, 0.3),
                new("cafes_density", MatchTarget.High, 0.3),
            ]),
        new(
            "family",
            "adapté aux familles",
            "family-friendly",
            "aile dostu",
            [
                new("education_accessibility", MatchTarget.High, 0.4),
                new("greenery", MatchTarget.High, 0.3),
                new("healthcare_accessibility", MatchTarget.High, 0.3),
            ]),
        new(
            "student",
            "adapté aux étudiants",
            "student-friendly",
            "öğrenci dostu",
            [
                new("education_accessibility", MatchTarget.High, 0.4),
                new("transport_accessibility", MatchTarget.High, 0.3),
                new("cafes_density", MatchTarget.High, 0.3),
            ]),
        new(
            "everyday",
            "pratique au quotidien",
            "convenient for daily life",
            "günlük hayata uygun",
            [
                new("walkability", MatchTarget.High, 0.4),
                new("land_use_diversity", MatchTarget.High, 0.3),
                new("transport_accessibility", MatchTarget.High, 0.3),
            ]),
    ];

    public static ConceptDefinition? Find(string id) =>
        All.FirstOrDefault(concept => concept.Id == id);
}
