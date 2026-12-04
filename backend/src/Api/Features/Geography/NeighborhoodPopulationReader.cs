using Npgsql;

namespace NeighbourhoodExplorer.Api.Features.Geography;

public static class NeighborhoodPopulationReader
{
    public static async Task<IReadOnlyDictionary<long, double>> ReadAsync(
        NpgsqlDataSource dataSource,
        long districtId,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT
                n.id,
                COALESCE(w.population_estimated, w.population_raw)
            FROM admin_area n
            LEFT JOIN LATERAL (
                SELECT population_raw, population_estimated
                FROM worldpop_neighborhood_sum
                WHERE admin_area_id = n.id
                ORDER BY grid_year DESC
                LIMIT 1
            ) w ON true
            WHERE n.level = 'neighborhood'
              AND n.parent_id = @district_id
            ORDER BY n.id
            """;

        var populations = new Dictionary<long, double>();

        await using var command = dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("district_id", districtId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            if (!reader.IsDBNull(1))
            {
                var population = reader.GetDouble(1);
                if (double.IsFinite(population) && population > 0)
                {
                    populations[reader.GetInt64(0)] = population;
                }
            }
        }

        return populations;
    }
}
