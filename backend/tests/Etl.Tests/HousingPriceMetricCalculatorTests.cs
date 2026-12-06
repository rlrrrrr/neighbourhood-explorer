using NeighbourhoodExplorer.Etl.Database;
using NeighbourhoodExplorer.Etl.Housing;

namespace NeighbourhoodExplorer.Etl.Tests;

public class HousingPriceMetricCalculatorTests
{
    [Fact]
    public void Stores_the_price_as_raw_value_and_its_percentile_as_normalized_value()
    {
        HousingPriceMatch[] matches =
        [
            new(new HousingPriceRow(2, "A", "a", 100), 1, "a", "name"),
            new(new HousingPriceRow(3, "A", "b", 200), 2, "b", "name"),
            new(new HousingPriceRow(4, "A", "c", 300), 3, "c", "name"),
        ];

        var metrics = HousingPriceMetricCalculator.Calculate(matches);
        var series = Assert.Single(metrics.Series);

        Assert.Equal("housing_price_per_m2", series.Definition.Key);
        Assert.Equal([100, 200, 300], series.Values.Select(value => value.RawValue));
        Assert.Equal([0, 0.5, 1], series.Values.Select(value => value.NormalizedValue));
    }

    [Fact]
    public void Marks_cheap_neighborhoods_as_preferred()
    {
        var definition = HousingPriceMetricCatalog.PricePerM2;

        Assert.Equal(MetricPolarity.LowerIsBetter, definition.Polarity);
        Assert.Equal("estimated", definition.QualityFlag.ToWireValue());
        Assert.Equal("fr", definition.French.Locale);
        Assert.Equal("en", definition.English.Locale);
        Assert.NotEmpty(definition.French.Description);
        Assert.NotEmpty(definition.English.Description);
    }
}
