using NeighbourhoodExplorer.Etl.Housing;
using NeighbourhoodExplorer.Etl.Ibb;

namespace NeighbourhoodExplorer.Etl.Tests;

public class HousingPriceMatcherTests
{
    [Fact]
    public void Matches_neighborhoods_by_normalized_name()
    {
        var targets = Targets();
        var rows = new[] { Row("Kadıköy", "Moda Mahallesi", 3000) };

        var result = HousingPriceMatcher.Match(rows, targets, NoAliases());

        var match = Assert.Single(result.Matches);
        Assert.Equal(1, match.AdminAreaId);
        Assert.Equal("name", match.Method);
        Assert.Empty(result.Unmatched);
    }

    [Fact]
    public void Matches_a_known_alias_and_records_it()
    {
        var targets = Targets();
        var aliases = IbbNeighborhoodAliasTable.From(
            [new IbbNeighborhoodAlias("kadikoy", "piripasa", "piri pasa")]);
        var rows = new[] { Row("Kadıköy", "Piripaşa", 4000) };

        var result = HousingPriceMatcher.Match(rows, targets, aliases);

        Assert.Equal(2, Assert.Single(result.Matches).AdminAreaId);
        Assert.Equal("alias", Assert.Single(result.Matches).Method);
        Assert.Equal("Piri Paşa Mahallesi", Assert.Single(result.AliasMatches).OsmNeighborhood);
    }

    [Fact]
    public void Keeps_the_first_row_when_two_names_point_to_the_same_neighborhood()
    {
        var targets = Targets();
        var rows = new[]
        {
            Row("Kadıköy", "Moda", 3000),
            Row("Kadıköy", "Moda", 2000),
        };

        var result = HousingPriceMatcher.Match(rows, targets, NoAliases());

        Assert.Equal(3000, Assert.Single(result.Matches).Row.PriceUsdPerM2);
        Assert.Single(result.Unmatched);
    }

    [Fact]
    public void Separates_matched_rows_without_price()
    {
        var targets = Targets();
        var rows = new[]
        {
            Row("Kadıköy", "Moda", null),
            Row("Kadıköy", "Caferağa", 2900),
        };

        var result = HousingPriceMatcher.Match(rows, targets, NoAliases());

        Assert.Equal(3, Assert.Single(result.Matches).AdminAreaId);
        Assert.Equal(1, Assert.Single(result.WithoutPrice).AdminAreaId);
        Assert.Empty(result.Unmatched);
    }

    [Fact]
    public void Reports_unmatched_rows_with_candidates_from_the_same_district()
    {
        var targets = Targets();
        var rows = new[] { Row("Kadıköy", "Quartier inconnu", 1200) };

        var result = HousingPriceMatcher.Match(rows, targets, NoAliases());

        var unmatched = Assert.Single(result.Unmatched);
        Assert.Equal(1200, unmatched.Row.PriceUsdPerM2);
        Assert.Contains("Moda Mahallesi", unmatched.Candidates);
        Assert.DoesNotContain("Başka İlçe Mahallesi", unmatched.Candidates);
    }

    private static HousingPriceRow Row(string district, string neighborhood, double? price) =>
        new(2, district, neighborhood, price);

    private static IReadOnlyList<HousingPriceTarget> Targets() =>
    [
        new(1, "kadikoy", "moda", "Moda Mahallesi"),
        new(2, "kadikoy", "piri pasa", "Piri Paşa Mahallesi"),
        new(3, "kadikoy", "caferaga", "Caferağa Mahallesi"),
        new(4, "baska ilce", "moda", "Başka İlçe Mahallesi"),
    ];

    private static IbbNeighborhoodAliasTable NoAliases() => IbbNeighborhoodAliasTable.From([]);
}
