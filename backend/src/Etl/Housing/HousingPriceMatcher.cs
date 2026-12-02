using NeighbourhoodExplorer.Etl.Aliases;
using NeighbourhoodExplorer.Etl.Ibb;

namespace NeighbourhoodExplorer.Etl.Housing;

public sealed record HousingPriceTarget(
    long AdminAreaId,
    string DistrictNormalized,
    string NeighborhoodNormalized,
    string NeighborhoodName);

public sealed record HousingPriceMatch(
    HousingPriceRow Row,
    long AdminAreaId,
    string NeighborhoodName,
    string Method);

public sealed record HousingPriceAliasMatch(
    string District,
    string Neighborhood,
    string OsmNeighborhood);

public sealed record HousingPriceUnmatched(
    HousingPriceRow Row,
    IReadOnlyList<string> Candidates);

public sealed record HousingPriceMatchResult(
    IReadOnlyList<HousingPriceMatch> Matches,
    IReadOnlyList<HousingPriceMatch> WithoutPrice,
    IReadOnlyList<HousingPriceUnmatched> Unmatched,
    IReadOnlyList<HousingPriceAliasMatch> AliasMatches);

public static class HousingPriceMatcher
{
    public static HousingPriceMatchResult Match(
        IReadOnlyList<HousingPriceRow> rows,
        IReadOnlyList<HousingPriceTarget> targets,
        NeighborhoodAliasTable aliases)
    {
        var byKey = new Dictionary<(string District, string Neighborhood), HousingPriceTarget>();
        foreach (var target in targets.OrderBy(target => target.AdminAreaId))
        {
            byKey.TryAdd(
                (target.DistrictNormalized, target.NeighborhoodNormalized),
                target);
        }

        var usedIds = new HashSet<long>();
        var matches = new List<HousingPriceMatch>(rows.Count);
        var withoutPrice = new List<HousingPriceMatch>();
        var unmatched = new List<HousingPriceUnmatched>();
        var aliasMatches = new List<HousingPriceAliasMatch>();

        foreach (var row in rows)
        {
            var district = NeighborhoodNameNormalizer.NormalizeDistrict(row.District);
            var neighborhood = NeighborhoodNameNormalizer.NormalizeNeighborhood(row.Neighborhood);
            var key = (district, neighborhood);
            HousingPriceTarget? target = null;
            string? method = null;

            if (byKey.TryGetValue(key, out var exact) && !usedIds.Contains(exact.AdminAreaId))
            {
                target = exact;
                method = "name";
            }
            else if (aliases.TryResolve(district, neighborhood, out var alias)
                && byKey.TryGetValue((district, alias), out var aliasTarget)
                && !usedIds.Contains(aliasTarget.AdminAreaId))
            {
                target = aliasTarget;
                method = "alias";
                aliasMatches.Add(new HousingPriceAliasMatch(
                    row.District,
                    row.Neighborhood,
                    aliasTarget.NeighborhoodName));
            }

            if (target is null || method is null)
            {
                unmatched.Add(new HousingPriceUnmatched(row, Candidates(targets, usedIds, district)));
                continue;
            }

            usedIds.Add(target.AdminAreaId);
            var match = new HousingPriceMatch(row, target.AdminAreaId, target.NeighborhoodName, method);
            if (row.PriceUsdPerM2.HasValue)
            {
                matches.Add(match);
            }
            else
            {
                withoutPrice.Add(match);
            }
        }

        return new HousingPriceMatchResult(matches, withoutPrice, unmatched, aliasMatches);
    }

    private static IReadOnlyList<string> Candidates(
        IReadOnlyList<HousingPriceTarget> targets,
        HashSet<long> usedIds,
        string district)
    {
        return targets
            .Where(target =>
                string.Equals(target.DistrictNormalized, district, StringComparison.Ordinal)
                && !usedIds.Contains(target.AdminAreaId))
            .Select(target => target.NeighborhoodName)
            .OrderBy(name => name, StringComparer.Ordinal)
            .Take(8)
            .ToList();
    }
}
