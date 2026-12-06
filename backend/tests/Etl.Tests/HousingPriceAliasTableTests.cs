using NeighbourhoodExplorer.Etl.Aliases;

namespace NeighbourhoodExplorer.Etl.Tests;

public sealed class HousingPriceAliasTableTests
{
    [Fact]
    public void Loads_the_nine_validated_Endeksa_aliases()
    {
        var path = Path.Combine(
            AppContext.BaseDirectory,
            "Housing",
            "Aliases",
            "endeksa-neighborhood-aliases.json");

        var aliases = NeighborhoodAliasTable.Load(path);

        Assert.Equal(24, aliases.All.Count);
        Assert.True(aliases.TryResolve("fatih", "hirka i serif", out var osmNeighborhood));
        Assert.Equal("hirka-i serif", osmNeighborhood);
        Assert.True(aliases.TryResolve("bakirkoy", "atakoy 2 5 6. kisim", out var atakoy));
        Assert.Equal("atakoy 2-5-6. kisim", atakoy);
    }
}
