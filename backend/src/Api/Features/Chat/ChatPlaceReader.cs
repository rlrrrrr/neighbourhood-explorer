using Npgsql;

namespace NeighbourhoodExplorer.Api.Features.Chat;

public sealed record ChatPlace(
    long Id,
    string Name,
    string Level,
    long? DistrictId,
    string? DistrictName,
    string NormalizedName);

public sealed record ChatPlaces(
    IReadOnlyList<ChatPlace> Districts,
    IReadOnlyList<ChatPlace> Neighborhoods)
{
    public ChatPlace? FindNeighborhood(long neighborhoodId) =>
        Neighborhoods.FirstOrDefault(place => place.Id == neighborhoodId);
}

public static class ChatPlaceReader
{
    public static async Task<ChatPlaces> ReadAsync(
        NpgsqlDataSource dataSource,
        long cityId,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT
                a.id,
                a.name,
                a.level,
                a.name_normalized,
                parent.id,
                parent.name
            FROM admin_area a
            LEFT JOIN admin_area parent ON parent.id = a.parent_id
            WHERE (a.level = 'district' AND a.parent_id = @city_id)
               OR (a.level = 'neighborhood'
                   AND parent.level = 'district'
                   AND parent.parent_id = @city_id)
            ORDER BY a.level, a.id
            """;

        var districts = new List<ChatPlace>();
        var neighborhoods = new List<ChatPlace>();

        await using var command = dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("city_id", cityId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var level = reader.GetString(2);
            var place = new ChatPlace(
                reader.GetInt64(0),
                reader.GetString(1),
                level,
                reader.IsDBNull(4) ? null : reader.GetInt64(4),
                reader.IsDBNull(5) ? null : reader.GetString(5),
                reader.GetString(3));

            if (level == "district")
            {
                districts.Add(place);
            }
            else
            {
                neighborhoods.Add(place);
            }
        }

        return new ChatPlaces(districts, neighborhoods);
    }
}
