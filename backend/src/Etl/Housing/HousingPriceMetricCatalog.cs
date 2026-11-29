using NeighbourhoodExplorer.Etl.Database;

namespace NeighbourhoodExplorer.Etl.Housing;

public static class HousingPriceMetricCatalog
{
    public static MetricDefinition PricePerM2 { get; } = new(
        "housing_price_per_m2",
        "Housing",
        "USD/m²",
        MetricPolarity.LowerIsBetter,
        0,
        MetricQualityFlag.Estimated,
        "Prix de vente estimé d'un mètre carré de logement dans le quartier, d'après " +
        "les données Endeksa de septembre 2026. Un prix plus bas signifie un quartier " +
        "moins cher, mais ne dit rien de la qualité du logement ni des revenus des " +
        "habitants.",
        new MetricTranslation(
            "fr",
            "Prix de vente au m²",
            "Prix estimé d'un mètre carré de logement dans le quartier, en dollars " +
            "américains, d'après Endeksa (septembre 2026). C'est un prix de vente, pas " +
            "un loyer ni une mesure de l'abordabilité : le revenu des habitants n'est " +
            "pas connu.",
            "le prix de vente au m²"),
        new MetricTranslation(
            "en",
            "Sale price per m²",
            "Estimated sale price of one square metre of housing in the neighbourhood, " +
            "in US dollars, from Endeksa (September 2026). This is a sale price, not " +
            "rent or affordability: residents' income is not known.",
            "the sale price per m²"));

    public static string SourceMethodology =>
        "Endeksa, prix de vente au m² par mahalle, période 2026-09. Les lignes dont le " +
        "prix est vide et celles dont le nom ne correspond à aucun mahalle OSM sont " +
        "exclues et listées dans le rapport de contrôle. Valeur brute = prix en USD/m², " +
        "valeur normalisée = rang percentile du prix (un prix bas correspond à un rang " +
        "bas ; la polarité lower_is_better indique qu'un prix bas est préférable).";
}
