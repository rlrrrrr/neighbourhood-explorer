using System.Text;
using System.Text.Json;
using static NeighbourhoodExplorer.Etl.Reports.CheckReportFormat;

namespace NeighbourhoodExplorer.Etl.Housing;

public sealed record HousingPriceNeighborhoodResult(
    string DistrictName,
    string NeighborhoodName,
    long AdminAreaId,
    double PriceUsdPerM2,
    double Normalized,
    string MatchMethod);

public sealed record HousingPriceCheckReport(
    string SourceId,
    string DataSourceId,
    string SourceName,
    string SourceUrl,
    string License,
    string AttributionText,
    string SourceVersion,
    string ChecksumSha256,
    string DataFile,
    string Period,
    string SourceSystem,
    DateOnly ObservedAt,
    DateTimeOffset ComputedAt,
    int Rows,
    int Districts,
    int NeighborhoodTargets,
    int ExpectedRows,
    int ExpectedDistricts,
    int ExpectedNeighborhoods,
    int PriceCount,
    int EmptyPriceCount,
    IReadOnlyList<HousingPriceNeighborhoodResult> Neighborhoods,
    IReadOnlyList<HousingPriceAliasMatch> AliasMatches,
    IReadOnlyList<HousingPriceMatch> WithoutPrice,
    IReadOnlyList<HousingPriceUnmatched> Unmatched,
    IReadOnlyList<string> Failures);

public static class HousingPriceCheckReportWriter
{
    public static async Task WriteAsync(
        string dataDirectory,
        HousingPriceCheckReport report,
        CancellationToken cancellationToken)
    {
        var directory = Path.Combine(dataDirectory, "processed", report.SourceId);
        Directory.CreateDirectory(directory);

        await File.WriteAllTextAsync(
            Path.Combine(directory, "housing-price-check.md"),
            BuildMarkdown(report),
            cancellationToken);
        await File.WriteAllTextAsync(
            Path.Combine(directory, "housing-price-check.json"),
            JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }),
            cancellationToken);
        await File.WriteAllTextAsync(
            Path.Combine(directory, "housing-price-mahalle.csv"),
            BuildCsv(report),
            cancellationToken);
    }

    private static string BuildMarkdown(HousingPriceCheckReport report)
    {
        var prices = report.Neighborhoods
            .Select(item => item.PriceUsdPerM2)
            .OrderBy(value => value)
            .ToList();
        var normalized = report.Neighborhoods
            .Select(item => item.Normalized)
            .OrderBy(value => value)
            .ToList();

        var builder = new StringBuilder();
        builder.AppendLine($"# Contrôle des prix de vente — {report.SourceId}");
        builder.AppendLine();
        builder.AppendLine(report.Failures.Count == 0
            ? "**Résultat : conforme.**"
            : "**Résultat : non conforme.**");
        builder.AppendLine();
        builder.AppendLine("## Source");
        builder.AppendLine();
        builder.AppendLine("| Champ | Valeur |");
        builder.AppendLine("|---|---|");
        builder.AppendLine($"| Jeu | {Escape(report.SourceName)} |");
        builder.AppendLine($"| URL | {Escape(report.SourceUrl)} |");
        builder.AppendLine($"| Version | {Escape(report.SourceVersion)} |");
        builder.AppendLine($"| Licence | {Escape(report.License)} |");
        builder.AppendLine($"| Attribution | {Escape(report.AttributionText)} |");
        builder.AppendLine($"| `data_source` | `{report.DataSourceId}` |");
        builder.AppendLine($"| Fichier | `{Escape(Path.GetFileName(report.DataFile))}` |");
        builder.AppendLine($"| SHA-256 | `{report.ChecksumSha256}` |");
        builder.AppendLine($"| Source déclarée dans le fichier | {Escape(report.SourceSystem)} |");
        builder.AppendLine($"| `reference_period` | {Escape(report.Period)} |");
        builder.AppendLine(
            $"| `observed_at` | {report.ObservedAt:yyyy-MM-dd} (fin de la période déclarée) |");
        builder.AppendLine($"| Calculé le | {report.ComputedAt:yyyy-MM-dd HH:mm:ss} UTC |");
        builder.AppendLine();
        builder.AppendLine("## Couverture");
        builder.AppendLine();
        builder.AppendLine("| Contrôle | Valeur | Attendu |");
        builder.AppendLine("|---|---:|---:|");
        builder.AppendLine($"| Lignes du fichier | {report.Rows} | {report.ExpectedRows} |");
        builder.AppendLine($"| Ilçe du fichier | {report.Districts} | {report.ExpectedDistricts} |");
        builder.AppendLine(
            $"| Mahalles OSM disponibles | {report.NeighborhoodTargets} | " +
            $"{report.ExpectedNeighborhoods} |");
        builder.AppendLine($"| Lignes avec prix | {report.PriceCount} | — |");
        builder.AppendLine($"| Lignes sans prix | {report.EmptyPriceCount} | — |");
        builder.AppendLine($"| Valeurs écrites | {report.Neighborhoods.Count} | — |");
        builder.AppendLine($"| Appariements par alias | {report.AliasMatches.Count} | — |");
        builder.AppendLine($"| Lignes non appariées | {report.Unmatched.Count} | — |");
        builder.AppendLine();
        builder.AppendLine("## Métrique");
        builder.AppendLine();
        builder.AppendLine(
            "| Métrique | Unité | Qualité | Valeurs | Brut min | Brut médian | Brut max | " +
            "Normalisé min | Normalisé médian | Normalisé max |");
        builder.AppendLine("|---|---|---|---:|---:|---:|---:|---:|---:|---:|");
        builder.AppendLine(
            $"| `{HousingPriceMetricCatalog.PricePerM2.Key}` | USD/m² | estimated | " +
            $"{prices.Count} | {Number(prices.FirstOrDefault(), "0")} | " +
            $"{Number(Median(prices), "0")} | {Number(prices.LastOrDefault(), "0")} | " +
            $"{Number(normalized.FirstOrDefault(), "0.###")} | " +
            $"{Number(Median(normalized), "0.###")} | " +
            $"{Number(normalized.LastOrDefault(), "0.###")} |");
        builder.AppendLine();
        builder.AppendLine("## Appariements par alias");
        builder.AppendLine();
        if (report.AliasMatches.Count == 0)
        {
            builder.AppendLine("Aucun.");
        }
        else
        {
            builder.AppendLine("| Ilçe | Nom Endeksa | Mahalle OSM |");
            builder.AppendLine("|---|---|---|");
            foreach (var alias in report.AliasMatches)
            {
                builder.AppendLine(
                    $"| {Escape(alias.District)} | {Escape(alias.Neighborhood)} | " +
                    $"{Escape(alias.OsmNeighborhood)} |");
            }
        }

        builder.AppendLine();
        builder.AppendLine("## Lignes sans prix");
        builder.AppendLine();
        if (report.WithoutPrice.Count == 0)
        {
            builder.AppendLine("Aucune.");
        }
        else
        {
            builder.AppendLine("| Ilçe | Mahalle (Endeksa) | Mahalle OSM |");
            builder.AppendLine("|---|---|---|");
            foreach (var item in report.WithoutPrice)
            {
                builder.AppendLine(
                    $"| {Escape(item.Row.District)} | {Escape(item.Row.Neighborhood)} | " +
                    $"{Escape(item.NeighborhoodName)} |");
            }
        }

        builder.AppendLine();
        builder.AppendLine("## Lignes sans mahalle OSM");
        builder.AppendLine();
        if (report.Unmatched.Count == 0)
        {
            builder.AppendLine("Aucune.");
        }
        else
        {
            builder.AppendLine("| Ilçe | Mahalle (Endeksa) | Prix | Candidats OSM |");
            builder.AppendLine("|---|---|---:|---|");
            foreach (var row in report.Unmatched)
            {
                builder.AppendLine(
                    $"| {Escape(row.Row.District)} | {Escape(row.Row.Neighborhood)} | " +
                    $"{(row.Row.PriceUsdPerM2.HasValue ? Number(row.Row.PriceUsdPerM2.Value, "0") : "vide")} | " +
                    $"{Escape(string.Join(", ", row.Candidates))} |");
            }
        }

        builder.AppendLine();
        builder.AppendLine("## Échecs");
        builder.AppendLine();
        if (report.Failures.Count == 0)
        {
            builder.AppendLine("Aucun.");
        }
        else
        {
            foreach (var failure in report.Failures)
            {
                builder.AppendLine($"- {Escape(failure)}");
            }
        }

        builder.AppendLine();
        builder.AppendLine("## Méthode et limites");
        builder.AppendLine();
        builder.AppendLine($"- {HousingPriceMetricCatalog.PricePerM2.Methodology}");
        builder.AppendLine($"- {HousingPriceMetricCatalog.SourceMethodology}");
        builder.AppendLine(
            "- Le prix est une estimation de prix de vente, pas un loyer ni une mesure " +
            "d'abordabilité : le revenu des habitants n'est pas connu.");
        builder.AppendLine(
            "- Seuls les mahalles dont le nom correspond à un mahalle OSM reçoivent une " +
            "valeur ; les doublons de nom sont attribués au premier arrivé. Les lignes " +
            "exclues sont listées ci-dessus, jamais imputées.");
        builder.AppendLine(
            "- `published_at` du manifeste est la date de mise à disposition du fichier, " +
            "pas une date de publication vérifiée auprès d'Endeksa.");

        return builder.ToString();
    }

    private static string BuildCsv(HousingPriceCheckReport report)
    {
        var builder = new StringBuilder();
        builder.AppendLine(
            "district,neighborhood,admin_area_id,price_usd_per_m2,normalized,match_method");
        foreach (var item in report.Neighborhoods)
        {
            builder.AppendLine(
                $"{CsvField(item.DistrictName)},{CsvField(item.NeighborhoodName)}," +
                $"{item.AdminAreaId},{Number(item.PriceUsdPerM2, "0")}," +
                $"{Number(item.Normalized, "0.######")},{item.MatchMethod}");
        }

        return builder.ToString();
    }
}
