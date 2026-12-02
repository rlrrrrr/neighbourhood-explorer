using NeighbourhoodExplorer.Etl.Aliases;
using NeighbourhoodExplorer.Etl.Database;
using NeighbourhoodExplorer.Etl.Housing;
using NeighbourhoodExplorer.Etl.Infrastructure;
using NeighbourhoodExplorer.Etl.Manifests;
using NeighbourhoodExplorer.Etl.Pipelines;
using Npgsql;
using Testcontainers.PostgreSql;

namespace NeighbourhoodExplorer.Etl.Tests;

public sealed class HousingPricePipelineTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer container = new PostgreSqlBuilder("postgis/postgis:16-3.4")
        .Build();

    private NpgsqlDataSource dataSource = null!;
    private long modaId;
    private long caferagaId;
    private string dataDirectory = null!;

    public async Task InitializeAsync()
    {
        await container.StartAsync();
        dataSource = NpgsqlDataSource.Create(container.GetConnectionString());
        await EtlSchema.EnsureAsync(dataSource, CancellationToken.None);
        await SeedAsync();

        dataDirectory = Path.Combine(Path.GetTempPath(), $"housing-test-{Guid.NewGuid():N}");
        var rawDirectory = Path.Combine(dataDirectory, "raw", "endeksa-test");
        Directory.CreateDirectory(rawDirectory);
        await File.WriteAllTextAsync(
            Path.Combine(rawDirectory, "prices.csv"),
            """
            ilce_endeksa,mahalle_endeksa,usd_per_m2,period,source
            Kadıköy,Moda,3000,2026-09,Endeksa
            Kadıköy,Caferağa,2000,2026-09,Endeksa
            Kadıköy,Fenerbahçe,,2026-09,Endeksa
            Kadıköy,Quartier inconnu,,2026-09,Endeksa
            """);
    }

    public async Task DisposeAsync()
    {
        await dataSource.DisposeAsync();
        await container.DisposeAsync();
        if (Directory.Exists(dataDirectory))
        {
            Directory.Delete(dataDirectory, true);
        }
    }

    [Fact]
    public async Task Writes_the_metric_and_the_control_report()
    {
        var pipeline = new HousingPricePipeline(
            dataSource,
            new TextWriterEtlConsole(TextWriter.Null),
            TimeProvider.System,
            NeighborhoodAliasTable.From([]));
        var outcome = await pipeline.RunAsync(
            new EtlPipelineRequest(Manifest(), dataDirectory, null),
            CancellationToken.None);

        Assert.True(outcome.Success, outcome.ErrorMessage);
        Assert.Equal(2, outcome.RowCounts["metric_values"]);
        Assert.Equal(0, outcome.RowCounts["alias_matches"]);
        Assert.Equal(1, outcome.RowCounts["without_price"]);

        Assert.Equal(3000, await PriceAsync(modaId));
        Assert.Equal(1, await NormalizedAsync(modaId));
        Assert.Equal(2000, await PriceAsync(caferagaId));
        Assert.Equal(0, await NormalizedAsync(caferagaId));

        var processed = Path.Combine(dataDirectory, "processed", "endeksa-test");
        Assert.True(File.Exists(Path.Combine(processed, "housing-price-check.md")));
        Assert.True(File.Exists(Path.Combine(processed, "housing-price-check.json")));
        Assert.True(File.Exists(Path.Combine(processed, "housing-price-mahalle.csv")));
    }

    private static SourceManifest Manifest() => new()
    {
        Id = "endeksa-test",
        Name = "Prix de vente au m² (test)",
        Organization = "Endeksa",
        Url = "https://example.invalid/",
        License = "test",
        AttributionText = "test",
        RetrievedAt = "2026-11-29",
        ReferencePeriod = "2026-09",
        ObservedAt = "2026-09-30",
        PublishedAt = "2026-11-29",
        Format = "csv",
        ChecksumSha256 = string.Empty,
        VerifiedBy = "test",
        VerifiedAt = "2026-11-29",
        Steps = [],
        Outputs = [],
        Metrics = ["housing_price_per_m2"],
        Pipeline = PipelineId.EndeksaHousingPrices,
        ExpectedCounts = ExpectedCounts.Empty
            .With(ExpectedCountField.Rows, 4)
            .With(ExpectedCountField.Districts, 1)
            .With(ExpectedCountField.Neighborhoods, 3),
    };

    private async Task<double> PriceAsync(long adminAreaId)
    {
        await using var command = dataSource.CreateCommand(
            """
            SELECT v.raw_value
            FROM metric_value v
            JOIN metric_definition m ON m.id = v.metric_id
            WHERE v.admin_area_id = @id AND m.key = 'housing_price_per_m2'
            """);
        command.Parameters.AddWithValue("id", adminAreaId);
        return Convert.ToDouble(await command.ExecuteScalarAsync());
    }

    private async Task<double> NormalizedAsync(long adminAreaId)
    {
        await using var command = dataSource.CreateCommand(
            """
            SELECT v.normalized_value
            FROM metric_value v
            JOIN metric_definition m ON m.id = v.metric_id
            WHERE v.admin_area_id = @id AND m.key = 'housing_price_per_m2'
            """);
        command.Parameters.AddWithValue("id", adminAreaId);
        return Convert.ToDouble(await command.ExecuteScalarAsync());
    }

    private async Task SeedAsync()
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        await using var transaction = (NpgsqlTransaction)await connection.BeginTransactionAsync();
        var provinceId = await InsertAreaAsync(connection, transaction, "province", "İstanbul", null);
        var districtId = await InsertAreaAsync(connection, transaction, "district", "Kadıköy", provinceId);
        modaId = await InsertAreaAsync(connection, transaction, "neighborhood", "Moda Mahallesi", districtId);
        caferagaId = await InsertAreaAsync(
            connection,
            transaction,
            "neighborhood",
            "Caferağa Mahallesi",
            districtId);
        await InsertAreaAsync(
            connection,
            transaction,
            "neighborhood",
            "Fenerbahçe Mahallesi",
            districtId);
        await transaction.CommitAsync();
    }

    private static async Task<long> InsertAreaAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string level,
        string name,
        long? parentId)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO admin_area
                (parent_id, level, country_code, name, name_normalized, geometry, centroid,
                 source_id, source_feature_id)
            VALUES
                (@parent_id, @level, 'TR', @name, @name,
                 ST_Multi(ST_GeomFromText('POLYGON((0 0, 0.01 0, 0.01 0.01, 0 0.01, 0 0))', 4326)),
                 ST_Centroid(ST_GeomFromText('POLYGON((0 0, 0.01 0, 0.01 0.01, 0 0.01, 0 0))', 4326)),
                 'test', @source_feature_id)
            RETURNING id
            """;
        command.Parameters.AddWithValue("parent_id", (object?)parentId ?? DBNull.Value);
        command.Parameters.AddWithValue("level", level);
        command.Parameters.AddWithValue("name", name);
        command.Parameters.AddWithValue("source_feature_id", $"{level}-{name}");
        return (long)(await command.ExecuteScalarAsync())!;
    }
}
