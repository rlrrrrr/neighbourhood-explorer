using System.Text.Json;
using System.Text.Json.Serialization;

namespace NeighbourhoodExplorer.Etl.Aliases;

public sealed record NeighborhoodAlias(
    [property: JsonPropertyName("district")] string District,
    [property: JsonPropertyName("neighborhood")] string Neighborhood,
    [property: JsonPropertyName("osmNeighborhood")] string OsmNeighborhood);

public sealed class NeighborhoodAliasTable
{
    private readonly IReadOnlyDictionary<(string District, string Neighborhood), string> aliases;

    private NeighborhoodAliasTable(
        IReadOnlyDictionary<(string District, string Neighborhood), string> aliases,
        IReadOnlyCollection<NeighborhoodAlias> all)
    {
        this.aliases = aliases;
        All = all;
    }

    public IReadOnlyCollection<NeighborhoodAlias> All { get; }

    public static NeighborhoodAliasTable Load(string path)
    {
        using var stream = File.OpenRead(path);
        var entries = JsonSerializer.Deserialize<List<NeighborhoodAlias>>(stream)
            ?? throw new InvalidOperationException($"table d'alias vide : {path}.");
        return From(entries);
    }

    public static NeighborhoodAliasTable From(IEnumerable<NeighborhoodAlias> entries)
    {
        var aliases = new Dictionary<(string District, string Neighborhood), string>();
        var all = new List<NeighborhoodAlias>();
        foreach (var entry in entries)
        {
            if (entry.District != NeighborhoodNameNormalizer.NormalizeDistrict(entry.District)
                || entry.Neighborhood != NeighborhoodNameNormalizer.NormalizeNeighborhood(entry.Neighborhood)
                || entry.OsmNeighborhood != NeighborhoodNameNormalizer.NormalizeNeighborhood(entry.OsmNeighborhood))
            {
                throw new InvalidOperationException(
                    $"alias İBB non normalisé : {entry.District} / {entry.Neighborhood} -> " +
                    $"{entry.OsmNeighborhood}.");
            }

            if (!aliases.TryAdd((entry.District, entry.Neighborhood), entry.OsmNeighborhood))
            {
                throw new InvalidOperationException(
                    $"alias İBB en double : {entry.District} / {entry.Neighborhood}.");
            }

            all.Add(entry);
        }

        return new NeighborhoodAliasTable(
            aliases,
            all
                .OrderBy(alias => alias.District, StringComparer.Ordinal)
                .ThenBy(alias => alias.Neighborhood, StringComparer.Ordinal)
                .ToList());
    }

    public bool TryResolve(string district, string neighborhood, out string osmNeighborhood) =>
        aliases.TryGetValue((district, neighborhood), out osmNeighborhood!);
}
