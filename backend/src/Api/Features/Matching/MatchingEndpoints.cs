using NeighbourhoodExplorer.Api.Features.Geography;
using NeighbourhoodExplorer.Api.Features.Metrics;
using NeighbourhoodExplorer.Api.Http;

namespace NeighbourhoodExplorer.Api.Features.Matching;

public static class MatchingEndpoints
{
    public static IEndpointRouteBuilder MapMatchingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/v1/match", MatchAsync);
        return endpoints;
    }

    private static async Task<IResult> MatchAsync(
        MatchRequest? request,
        DatabaseConnection database,
        CancellationToken cancellationToken)
    {
        if (database.DataSource is not { } dataSource)
        {
            return ApiProblems.DatabaseUnavailable();
        }

        var validation = MatchRequestValidator.Validate(request);
        if (!validation.IsValid)
        {
            return ApiProblems.BadRequest(validation.ErrorCode!, validation.ErrorDetail!);
        }

        var criteria = validation.Criteria!;
        if (!PlateCode.TryCreate(request!.CityId, out var plateCode))
        {
            return ApiProblems.BadRequest(
                "invalid_city",
                $"Aucun code de province valide ne correspond à {request.CityId}.");
        }

        var city = await CityReader.FindByPlateCodeAsync(
            dataSource,
            plateCode,
            cancellationToken);
        if (city is null)
        {
            return ApiProblems.NotFound(
                "city_not_found",
                $"Aucune province ne correspond à official_code {plateCode.ToOfficialCode()}.");
        }

        var requestedMetricKeys = criteria.Preferences
            .Select(preference => preference.MetricKey)
            .Concat(criteria.Reference?.Adjustments.Keys ?? [])
            .Distinct(StringComparer.Ordinal)
            .OrderBy(metricKey => metricKey, StringComparer.Ordinal)
            .ToList();

        var knownKeys = criteria.Reference is null
            ? await MetricsReader.ReadKnownKeysAsync(dataSource, requestedMetricKeys, cancellationToken)
            : await MetricsReader.ReadAllKnownKeysAsync(dataSource, cancellationToken);

        var unknownKeys = requestedMetricKeys
            .Where(metricKey => !knownKeys.Contains(metricKey))
            .ToList();
        if (unknownKeys.Count > 0)
        {
            return ApiProblems.BadRequest(
                "unknown_metric",
                $"Métrique(s) inconnue(s) : {string.Join(", ", unknownKeys)}.");
        }

        var metricKeys = knownKeys
            .OrderBy(metricKey => metricKey, StringComparer.Ordinal)
            .ToList();
        var neighborhoods = await MatchReader.ReadNeighborhoodValuesAsync(
            dataSource,
            city.Id,
            metricKeys,
            cancellationToken);

        var preferences = criteria.Preferences;
        if (criteria.Reference is { } referenceCriteria)
        {
            var reference = neighborhoods
                .FirstOrDefault(neighborhood =>
                    neighborhood.NeighborhoodId == referenceCriteria.NeighborhoodId);
            if (reference is null)
            {
                return ApiProblems.NotFound(
                    "reference_not_found",
                    $"Le quartier de référence {referenceCriteria.NeighborhoodId} n'appartient pas à cette province.");
            }

            preferences = criteria.Preferences
                .Concat(ReferenceCriteriaBuilder.Build(
                    new ReferenceCriteriaRequest(
                        criteria.Preferences,
                        reference.NormalizedValues,
                        referenceCriteria.Adjustments)))
                .ToList();
        }

        if (!preferences.Any(
                preference => preference.Target != MatchTarget.Any && preference.Weight > 0))
        {
            return ApiProblems.BadRequest(
                "no_scorable_reference",
                "Le quartier de référence n'a aucune valeur exploitable pour le calcul.");
        }

        var ranking = NeighborhoodScoreCalculator.ScoreNeighborhoods(
            new NeighborhoodScoreRequest(
                preferences,
                neighborhoods,
                criteria.Limit,
                criteria.Reference?.NeighborhoodId));

        return Results.Ok(ToResponse(ranking));
    }

    private static MatchResponse ToResponse(MatchRanking ranking) =>
        new(
            ranking.Results
                .Select(result => new MatchResultResponse(
                    result.NeighborhoodId,
                    result.Score,
                    result.Coverage,
                    result.IsPartial,
                    result.Contributions
                        .Select(contribution => new MatchContributionResponse(
                            contribution.MetricKey,
                            contribution.Contribution,
                            contribution.Normalized))
                        .ToList(),
                    result.Strengths,
                    result.Weaknesses))
                .ToList(),
            ranking.MethodVersion);
}
