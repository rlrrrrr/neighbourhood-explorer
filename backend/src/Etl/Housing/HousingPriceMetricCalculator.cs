using NeighbourhoodExplorer.Etl.Database;

namespace NeighbourhoodExplorer.Etl.Housing;

public static class HousingPriceMetricCalculator
{
    public static MetricCollection Calculate(IReadOnlyList<HousingPriceMatch> matches)
    {
        var prices = matches
            .Select(match => match.Row.PriceUsdPerM2!.Value)
            .ToArray();
        var normalized = PercentileRank.Normalize(prices);
        var values = matches
            .Select((match, index) => new MetricValue(
                match.AdminAreaId,
                prices[index],
                normalized[index]))
            .ToArray();

        return new MetricCollection(
            [new MetricSeries(HousingPriceMetricCatalog.PricePerM2, values)]);
    }
}
