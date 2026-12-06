using System.Globalization;
using System.Text;

namespace NeighbourhoodExplorer.Etl.Housing;

public sealed record HousingPriceRow(
    int LineNumber,
    string District,
    string Neighborhood,
    double? PriceUsdPerM2);

public sealed record HousingPriceReadResult(
    IReadOnlyList<HousingPriceRow> Rows,
    string Period,
    string Source,
    int RowCount,
    int PriceCount,
    int EmptyPriceCount);

public static class HousingPriceCsvReader
{
    private static readonly string[] Header =
        ["ilce_endeksa", "mahalle_endeksa", "usd_per_m2", "period", "source"];

    public static async Task<HousingPriceReadResult> ParseAsync(
        string path,
        string expectedPeriod,
        CancellationToken cancellationToken)
    {
        var lines = await File.ReadAllLinesAsync(path, cancellationToken);
        return Parse(lines, expectedPeriod);
    }

    public static HousingPriceReadResult Parse(
        IReadOnlyList<string> lines,
        string expectedPeriod)
    {
        if (lines.Count == 0)
        {
            throw new EtlFailureException("fichier Endeksa vide.");
        }

        var fields = ParseLine(lines[0], 1);
        if (!fields.Select(field => field.TrimStart('\uFEFF')).SequenceEqual(Header))
        {
            throw new EtlFailureException(
                $"en-tête Endeksa inattendu : {string.Join(',', fields)}.");
        }

        var rows = new List<HousingPriceRow>(lines.Count - 1);
        var periods = new HashSet<string>(StringComparer.Ordinal);
        var sources = new HashSet<string>(StringComparer.Ordinal);

        for (var index = 1; index < lines.Count; index++)
        {
            var lineNumber = index + 1;
            if (string.IsNullOrWhiteSpace(lines[index]))
            {
                throw new EtlFailureException($"ligne {lineNumber} vide dans le fichier Endeksa.");
            }

            var values = ParseLine(lines[index], lineNumber);
            if (values.Length != Header.Length)
            {
                throw new EtlFailureException(
                    $"ligne {lineNumber} : {values.Length} champs au lieu de {Header.Length}.");
            }

            var district = values[0].Trim();
            var neighborhood = values[1].Trim();
            var period = values[3].Trim();
            var source = values[4].Trim();
            if (district.Length == 0 || neighborhood.Length == 0)
            {
                throw new EtlFailureException(
                    $"ligne {lineNumber} : ilçe ou mahalle vide.");
            }

            if (!string.Equals(period, expectedPeriod, StringComparison.Ordinal))
            {
                throw new EtlFailureException(
                    $"ligne {lineNumber} : période « {period} » au lieu de « {expectedPeriod} ».");
            }

            periods.Add(period);
            sources.Add(source);
            rows.Add(new HousingPriceRow(
                lineNumber,
                district,
                neighborhood,
                ParsePrice(values[2], lineNumber)));
        }

        if (rows.Count == 0)
        {
            throw new EtlFailureException("fichier Endeksa sans ligne de prix.");
        }

        if (sources.Count != 1)
        {
            throw new EtlFailureException(
                $"plusieurs sources dans le fichier Endeksa : {string.Join(", ", sources)}.");
        }

        return new HousingPriceReadResult(
            rows,
            periods.Single(),
            sources.Single(),
            rows.Count,
            rows.Count(row => row.PriceUsdPerM2.HasValue),
            rows.Count(row => !row.PriceUsdPerM2.HasValue));
    }

    private static double? ParsePrice(string raw, int lineNumber)
    {
        var value = raw.Trim();
        if (value.Length == 0)
        {
            return null;
        }

        if (!double.TryParse(
                value,
                NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture,
                out var price)
            || !double.IsFinite(price)
            || price <= 0)
        {
            throw new EtlFailureException(
                $"ligne {lineNumber} : prix « {value} » illisible ou non positif.");
        }

        return price;
    }

    private static string[] ParseLine(string line, int lineNumber)
    {
        var fields = new List<string>();
        var current = new StringBuilder();
        var quoted = false;

        for (var index = 0; index < line.Length; index++)
        {
            var character = line[index];
            if (character == '"')
            {
                if (quoted && index + 1 < line.Length && line[index + 1] == '"')
                {
                    current.Append('"');
                    index++;
                    continue;
                }

                quoted = !quoted;
                continue;
            }

            if (character == ',' && !quoted)
            {
                fields.Add(current.ToString());
                current.Clear();
                continue;
            }

            current.Append(character);
        }

        if (quoted)
        {
            throw new EtlFailureException($"ligne {lineNumber} : champ CSV non fermé.");
        }

        fields.Add(current.ToString());
        return fields.ToArray();
    }
}
