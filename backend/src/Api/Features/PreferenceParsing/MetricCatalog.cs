namespace NeighbourhoodExplorer.Api.Features.PreferenceParsing;

public sealed record MetricVocabulary(
    string Key,
    string SubjectFr,
    string SubjectEn,
    string SubjectTr);

public static class MetricCatalog
{
    public static IReadOnlyList<MetricVocabulary> All { get; } =
    [
        new("cafes_density", "les cafés", "cafés", "kafeler"),
        new("culture", "les lieux culturels", "cultural venues", "kültür mekânları"),
        new("education_accessibility", "l'accès aux écoles", "access to schools", "okullara erişim"),
        new("greenery", "la verdure", "greenery", "yeşil alan"),
        new("healthcare_accessibility", "l'accès aux soins", "access to healthcare", "sağlık hizmetlerine erişim"),
        new("land_use_diversity", "la diversité des commerces et usages", "the mix of shops and uses", "ticaret ve kullanım çeşitliliği"),
        new("nightlife", "la vie nocturne", "nightlife", "gece hayatı"),
        new("population_density", "la densité de population", "population density", "nüfus yoğunluğu"),
        new("restaurant_density", "les restaurants", "restaurants", "restoranlar"),
        new("transport_accessibility", "l'accès aux transports en commun", "access to public transport", "toplu taşımaya erişim"),
        new("walkability", "la marchabilité", "walkability", "yürünebilirlik"),
        new("housing_price_per_m2", "le prix de vente au m²", "sale price per m²", "metrekare başına satış fiyatı"),
    ];

    public static IReadOnlyList<string> Keys { get; } =
        All.Select(metric => metric.Key).ToList();

    public static string Subject(string metricKey, string locale) =>
        All.FirstOrDefault(metric => metric.Key == metricKey) is { } metric
            ? locale switch
            {
                "en" => metric.SubjectEn,
                "tr" => metric.SubjectTr,
                _ => metric.SubjectFr,
            }
            : metricKey;
}
