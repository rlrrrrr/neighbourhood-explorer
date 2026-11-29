using NeighbourhoodExplorer.Etl.Housing;

namespace NeighbourhoodExplorer.Etl.Tests;

public class HousingPriceCsvReaderTests
{
    private const string Header = "ilce_endeksa,mahalle_endeksa,usd_per_m2,period,source";

    [Fact]
    public void Parses_prices_and_keeps_empty_prices_as_null()
    {
        string[] lines =
        [
            Header,
            "Kadıköy,Moda,3000,2026-09,Endeksa",
            "Kadıköy,Caferağa,,2026-09,Endeksa",
        ];

        var result = HousingPriceCsvReader.Parse(lines, "2026-09");

        Assert.Equal(2, result.RowCount);
        Assert.Equal(1, result.PriceCount);
        Assert.Equal(1, result.EmptyPriceCount);
        Assert.Equal("Endeksa", result.Source);
        Assert.Equal(3000, result.Rows[0].PriceUsdPerM2);
        Assert.Null(result.Rows[1].PriceUsdPerM2);
        Assert.Equal(3, result.Rows[1].LineNumber);
    }

    [Fact]
    public void Accepts_a_byte_order_mark_on_the_header()
    {
        string[] lines =
        [
            $"\uFEFF{Header}",
            "Kadıköy,Moda,3000,2026-09,Endeksa",
        ];

        var result = HousingPriceCsvReader.Parse(lines, "2026-09");

        Assert.Single(result.Rows);
    }

    [Fact]
    public void Rejects_an_unexpected_header()
    {
        string[] lines =
        [
            "ilce,mahalle,prix,periode,source",
            "Kadıköy,Moda,3000,2026-09,Endeksa",
        ];

        Assert.Throws<EtlFailureException>(() => HousingPriceCsvReader.Parse(lines, "2026-09"));
    }

    [Fact]
    public void Rejects_a_row_from_another_period()
    {
        string[] lines =
        [
            Header,
            "Kadıköy,Moda,3000,2026-08,Endeksa",
        ];

        Assert.Throws<EtlFailureException>(() => HousingPriceCsvReader.Parse(lines, "2026-09"));
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("-12")]
    [InlineData("0")]
    public void Rejects_an_unreadable_price(string price)
    {
        string[] lines = [Header, $"Kadıköy,Moda,{price},2026-09,Endeksa"];

        Assert.Throws<EtlFailureException>(() => HousingPriceCsvReader.Parse(lines, "2026-09"));
    }

    [Fact]
    public void Rejects_more_than_one_source_in_the_file()
    {
        string[] lines =
        [
            Header,
            "Kadıköy,Moda,3000,2026-09,Endeksa",
            "Kadıköy,Caferağa,2900,2026-09,Autre",
        ];

        Assert.Throws<EtlFailureException>(() => HousingPriceCsvReader.Parse(lines, "2026-09"));
    }
}
