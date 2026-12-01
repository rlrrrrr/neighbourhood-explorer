using System.Globalization;
using Npgsql;

namespace NeighbourhoodExplorer.Api.Features.Accounts;

public sealed class AdminAreaTargetCatalog(DatabaseConnection database) : ITargetCatalog
{
    private const string NeighborhoodTargetType = "neighborhood";

    public async Task<FavoriteTarget?> FindAsync(
        FavoriteTargetKey key,
        CancellationToken cancellationToken)
    {
        var targets = await FindManyAsync([key], cancellationToken);
        return targets.GetValueOrDefault(key);
    }

    public async Task<IReadOnlyDictionary<FavoriteTargetKey, FavoriteTarget>> FindManyAsync(
        IReadOnlyList<FavoriteTargetKey> keys,
        CancellationToken cancellationToken)
    {
        var targets = new Dictionary<FavoriteTargetKey, FavoriteTarget>();
        if (database.DataSource is not { } dataSource)
        {
            return targets;
        }

        var neighborhoodIds = keys
            .Where(key => string.Equals(key.TargetType, NeighborhoodTargetType, StringComparison.Ordinal))
            .Select(key => key.TargetId)
            .Distinct(StringComparer.Ordinal)
            .Select(ParseNeighborhoodId)
            .Where(id => id.HasValue)
            .Select(id => id.GetValueOrDefault())
            .ToArray();

        if (neighborhoodIds.Length == 0)
        {
            return targets;
        }

        await using var command = dataSource.CreateCommand("""
            SELECT n.id, n.name, d.name
            FROM admin_area n
            JOIN admin_area d ON d.id = n.parent_id
            WHERE n.level = 'neighborhood'
              AND d.level = 'district'
              AND n.id = ANY(@neighborhood_ids::bigint[])
            """);
        command.Parameters.AddWithValue("neighborhood_ids", neighborhoodIds);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var targetId = reader.GetInt64(0).ToString(CultureInfo.InvariantCulture);
            var target = new FavoriteTarget(
                NeighborhoodTargetType,
                targetId,
                reader.GetString(1),
                reader.GetString(2));

            targets[new FavoriteTargetKey(NeighborhoodTargetType, targetId)] = target;
        }

        return targets;
    }

    private static long? ParseNeighborhoodId(string targetId)
    {
        if (!long.TryParse(targetId, NumberStyles.None, CultureInfo.InvariantCulture, out var id))
        {
            return null;
        }

        return id;
    }
}
