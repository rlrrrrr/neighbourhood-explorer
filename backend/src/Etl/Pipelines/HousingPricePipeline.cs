using System.Globalization;
using NeighbourhoodExplorer.Etl.Aliases;
using NeighbourhoodExplorer.Etl.Data;
using NeighbourhoodExplorer.Etl.Database;
using NeighbourhoodExplorer.Etl.Housing;
using NeighbourhoodExplorer.Etl.Ibb;
using NeighbourhoodExplorer.Etl.Infrastructure;
using NeighbourhoodExplorer.Etl.Manifests;
using NeighbourhoodExplorer.Etl.Reports;
using Npgsql;

namespace NeighbourhoodExplorer.Etl.Pipelines;

public sealed class HousingPricePipeline(
    NpgsqlDataSource dataSource,
    IEtlConsole console,
    TimeProvider timeProvider,
    NeighborhoodAliasTable aliases) : IEtlPipeline
{
    public PipelineId Id => PipelineId.EndeksaHousingPrices;

    public async Task<EtlOutcome> RunAsync(
        EtlPipelineRequest request,
        CancellationToken cancellationToken)
    {
        var expectedRows = request.Manifest.ExpectedCounts.Require(
            ExpectedCountField.Rows,
            request.Manifest.Id);
        var expectedDistricts = request.Manifest.ExpectedCounts.Require(
            ExpectedCountField.Districts,
            request.Manifest.Id);
        var expectedNeighborhoods = request.Manifest.ExpectedCounts.Require(
            ExpectedCountField.Neighborhoods,
            request.Manifest.Id);
        var dataSourceId = request.Manifest.DataSourceId ?? request.Manifest.Id;
        var rawSourceId = request.Manifest.RawSourceId ?? request.Manifest.Id;

        var rawFile = SourceFileLocator.FindSingle(request.DataDirectory, rawSourceId, "*.csv");
        var checksum = await Sha256Hasher.ComputeFileAsync(rawFile, cancellationToken);
        if (!string.IsNullOrWhiteSpace(request.Manifest.ChecksumSha256)
            && !string.Equals(
                checksum,
                request.Manifest.ChecksumSha256,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new EtlFailureException(
                $"SHA-256 du fichier brut ({checksum}) différent de celui du manifeste " +
                $"({request.Manifest.ChecksumSha256}).");
        }

        var file = await HousingPriceCsvReader.ParseAsync(
            rawFile,
            request.Manifest.ReferencePeriod,
            cancellationToken);
        RequireCount(file.RowCount, expectedRows, "lignes");
        RequireCount(
            file.Rows.Select(row => NeighborhoodNameNormalizer.NormalizeDistrict(row.District)).Distinct().Count(),
            expectedDistricts,
            "ilçe");

        var computedAt = timeProvider.GetUtcNow();
        var observedAt = ParseObservedAt(request.Manifest);

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction =
            (NpgsqlTransaction)await connection.BeginTransactionAsync(cancellationToken);

        var targets = await LoadTargetsAsync(connection, transaction, cancellationToken);
        RequireCount(targets.Count, expectedNeighborhoods, "mahalles OSM");

        var match = HousingPriceMatcher.Match(file.Rows, targets, aliases);
        var metrics = HousingPriceMetricCalculator.Calculate(match.Matches);
        var series = metrics.Series[0];

        await MetricSeriesWriter.WriteAsync(
            new MetricSeriesWriteRequest(
                connection,
                transaction,
                new MetricCatalogSource(
                    dataSourceId,
                    request.Manifest.Name,
                    request.Manifest.Organization,
                    request.Manifest.Url,
                    request.Manifest.License,
                    request.Manifest.AttributionText,
                    HousingPriceMetricCatalog.SourceMethodology,
                    DateOnly.Parse(
                        request.Manifest.RetrievedAt!,
                        CultureInfo.InvariantCulture),
                    request.Manifest.SourceVersion ?? string.Empty),
                request.Manifest.ReferencePeriod,
                observedAt,
                computedAt,
                metrics.Series),
            cancellationToken);

        var failures = new List<string>();
        new MetricCoverageCheck
        {
            MetricKey = series.Definition.Key,
            ExpectedValues = match.Matches.Count,
            Values = series.Values,
        }.AppendFailures(failures);

        var valuesByNeighborhood = series.Values.ToDictionary(value => value.AdminAreaId);
        var neighborhoods = match.Matches
            .Select(item => new HousingPriceNeighborhoodResult(
                item.Row.District,
                item.NeighborhoodName,
                item.AdminAreaId,
                item.Row.PriceUsdPerM2!.Value,
                valuesByNeighborhood[item.AdminAreaId].NormalizedValue,
                item.Method))
            .ToList();

        var report = new HousingPriceCheckReport(
            request.Manifest.Id,
            dataSourceId,
            request.Manifest.Name,
            request.Manifest.Url,
            request.Manifest.License,
            request.Manifest.AttributionText,
            request.Manifest.SourceVersion ?? string.Empty,
            checksum,
            rawFile,
            file.Period,
            file.Source,
            observedAt,
            computedAt,
            file.RowCount,
            file.Rows.Select(row => NeighborhoodNameNormalizer.NormalizeDistrict(row.District)).Distinct().Count(),
            targets.Count,
            expectedRows,
            expectedDistricts,
            expectedNeighborhoods,
            file.PriceCount,
            file.EmptyPriceCount,
            neighborhoods,
            match.AliasMatches,
            match.WithoutPrice,
            match.Unmatched,
            failures);

        await HousingPriceCheckReportWriter.WriteAsync(
            request.DataDirectory,
            report,
            cancellationToken);

        var success = failures.Count == 0;
        if (success)
        {
            await transaction.CommitAsync(cancellationToken);
        }
        else
        {
            await transaction.RollbackAsync(cancellationToken);
        }

        console.WriteLine(
            $"ETL: Endeksa : {file.RowCount} lignes, {file.PriceCount} prix, " +
            $"{match.Matches.Count} valeurs écrites, {match.WithoutPrice.Count} sans prix, " +
            $"{match.Unmatched.Count} non appariées, {match.AliasMatches.Count} par alias.");
        console.WriteLine(
            $"ETL: rapport des prix : " +
            $"{Path.Combine(request.DataDirectory, "processed", request.Manifest.Id, "housing-price-check.md")}");

        return new EtlOutcome(
            success,
            checksum,
            new Dictionary<string, int>(StringComparer.Ordinal)
            {
                ["rows"] = file.RowCount,
                ["prices"] = file.PriceCount,
                ["empty_prices"] = file.EmptyPriceCount,
                ["matched"] = match.Matches.Count,
                ["without_price"] = match.WithoutPrice.Count,
                ["unmatched"] = match.Unmatched.Count,
                ["alias_matches"] = match.AliasMatches.Count,
                ["metric_values"] = series.Values.Count,
            },
            success ? null : string.Join(" ; ", failures));
    }

    private static async Task<IReadOnlyList<HousingPriceTarget>> LoadTargetsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT n.id, d.name, n.name
            FROM admin_area n
            JOIN admin_area d ON d.id = n.parent_id
            WHERE n.level = 'neighborhood' AND d.level = 'district'
            ORDER BY n.id
            """;

        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;

        var targets = new List<HousingPriceTarget>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var district = reader.GetString(1);
            var neighborhood = reader.GetString(2);
            targets.Add(new HousingPriceTarget(
                reader.GetInt64(0),
                NeighborhoodNameNormalizer.NormalizeDistrict(district),
                NeighborhoodNameNormalizer.NormalizeNeighborhood(neighborhood),
                neighborhood));
        }

        return targets;
    }

    private static DateOnly ParseObservedAt(SourceManifest manifest)
    {
        if (string.IsNullOrWhiteSpace(manifest.ObservedAt)
            || !DateOnly.TryParse(
                manifest.ObservedAt,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var observedAt))
        {
            throw new EtlFailureException(
                $"observed_at manquant ou illisible dans le manifeste : " +
                $"« {manifest.ObservedAt} ».");
        }

        return observedAt;
    }

    private static void RequireCount(int actual, int expected, string label)
    {
        if (actual != expected)
        {
            throw new EtlFailureException(
                $"Endeksa : {actual} {label} au lieu de {expected}.");
        }
    }
}
