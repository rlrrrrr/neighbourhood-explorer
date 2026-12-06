using Npgsql;

namespace NeighbourhoodExplorer.Api.Features.Matching;

public static class MatchReader
{
    public static async Task<IReadOnlyList<NeighborhoodMetricValues>> ReadNeighborhoodValuesAsync(
        NpgsqlDataSource dataSource,
        long cityId,
        IReadOnlyList<string> metricKeys,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT n.id, m.key, latest.normalized_value
            FROM admin_area n
            JOIN admin_area d
                ON d.id = n.parent_id
               AND d.level = 'district'
               AND d.parent_id = @city_id
            JOIN metric_definition m ON m.key = ANY(@metric_keys)
            LEFT JOIN LATERAL (
                SELECT v.normalized_value
                FROM metric_value v
                WHERE v.metric_id = m.id
                  AND v.admin_area_id = n.id
                ORDER BY v.observed_at DESC
                LIMIT 1
            ) latest ON true
            WHERE n.level = 'neighborhood'
            ORDER BY n.id, m.key
            """;

        var valuesByNeighborhood = new Dictionary<long, Dictionary<string, double>>();

        await using var command = dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("city_id", cityId);
        command.Parameters.AddWithValue("metric_keys", metricKeys.ToArray());
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var neighborhoodId = reader.GetInt64(0);
            if (!valuesByNeighborhood.TryGetValue(neighborhoodId, out var values))
            {
                values = new Dictionary<string, double>(StringComparer.Ordinal);
                valuesByNeighborhood[neighborhoodId] = values;
            }

            if (!reader.IsDBNull(2))
            {
                values[reader.GetString(1)] = reader.GetDouble(2);
            }
        }

        return valuesByNeighborhood
            .OrderBy(entry => entry.Key)
            .Select(entry => new NeighborhoodMetricValues(entry.Key, entry.Value))
            .ToList();
    }
}
