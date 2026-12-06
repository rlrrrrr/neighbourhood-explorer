using NeighbourhoodExplorer.Api.Features.Chat;

namespace NeighbourhoodExplorer.Api.Tests;

public sealed class NeighborhoodNameMatcherTests
{
    private static readonly ChatPlace Kadikoy = new(
        10, "Kadıköy", "district", null, null, "kadikoy");

    private static readonly ChatPlace Moda = new(
        11, "Moda Mahallesi", "neighborhood", 10, "Kadıköy", "moda mahallesi");

    private static readonly ChatPlace Fenerbahce = new(
        12, "Fenerbahçe Mahallesi", "neighborhood", 10, "Kadıköy", "fenerbahce mahallesi");

    private static readonly ChatPlace Cihangir = new(
        13, "Cihangir Mahallesi", "neighborhood", 14, "Beyoğlu", "cihangir mahallesi");

    private static readonly ChatPlace Beyoglu = new(
        14, "Beyoğlu", "district", null, null, "beyoglu");

    private static readonly ChatPlaces Places = new(
        [Kadikoy, Beyoglu],
        [Moda, Fenerbahce, Cihangir]);

    [Fact]
    public void Resolves_a_neighborhood_named_alone()
    {
        var resolution = NeighborhoodNameMatcher.ResolveExact(Places, "Moda");

        Assert.Equal(ReferenceResolutionKind.Neighborhood, resolution.Kind);
        Assert.Equal(Moda.Id, resolution.Candidates[0].Id);
    }

    [Fact]
    public void Resolves_a_district_named_alone()
    {
        var resolution = NeighborhoodNameMatcher.ResolveExact(Places, "Kadıköy");

        Assert.Equal(ReferenceResolutionKind.District, resolution.Kind);
        Assert.Equal(Kadikoy.Id, resolution.Candidates[0].Id);
    }

    [Fact]
    public void Resolves_a_neighborhood_inside_a_sentence_with_turkish_characters()
    {
        var resolution = NeighborhoodNameMatcher.Resolve(
            Places,
            "Je cherche comme Moda mais avec moins de cafés.");

        Assert.Equal(ReferenceResolutionKind.Neighborhood, resolution.Kind);
        Assert.Equal(Moda.Id, resolution.Candidates[0].Id);
    }

    [Fact]
    public void Prefers_the_neighborhood_when_its_district_is_also_named()
    {
        var resolution = NeighborhoodNameMatcher.Resolve(Places, "Un quartier comme Cihangir à Beyoğlu.");

        Assert.Equal(ReferenceResolutionKind.Neighborhood, resolution.Kind);
        Assert.Equal(Cihangir.Id, resolution.Candidates[0].Id);
    }

    [Fact]
    public void Prefers_the_district_when_a_neighborhood_shares_its_name_elsewhere()
    {
        var places = new ChatPlaces(
            [Kadikoy],
            [Moda, new ChatPlace(20, "Kadıköy Mahallesi", "neighborhood", 21, "Başakşehir", "kadikoy mahallesi")]);

        var resolution = NeighborhoodNameMatcher.Resolve(places, "Comme Kadıköy");

        Assert.Equal(ReferenceResolutionKind.District, resolution.Kind);
        Assert.Equal(Kadikoy.Id, resolution.Candidates[0].Id);
    }

    [Fact]
    public void Reports_ambiguity_when_several_neighborhoods_match()
    {
        var places = new ChatPlaces(
            [Kadikoy],
            [new ChatPlace(1, "Merkez Mahallesi", "neighborhood", 2, "A", "merkez mahallesi"),
                new ChatPlace(3, "Merkez Mahallesi", "neighborhood", 4, "B", "merkez mahallesi")]);

        var resolution = NeighborhoodNameMatcher.Resolve(places, "Je veux un quartier comme Merkez");

        Assert.Equal(ReferenceResolutionKind.Ambiguous, resolution.Kind);
        Assert.Equal(2, resolution.Candidates.Count);
    }

    [Fact]
    public void Ignores_a_message_without_a_known_place()
    {
        var resolution = NeighborhoodNameMatcher.Resolve(Places, "Je cherche un quartier calme.");

        Assert.Equal(ReferenceResolutionKind.None, resolution.Kind);
        Assert.Empty(resolution.Candidates);
    }
}
