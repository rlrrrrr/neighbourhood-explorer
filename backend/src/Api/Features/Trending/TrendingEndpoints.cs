using System.Globalization;
using Microsoft.EntityFrameworkCore;
using NeighbourhoodExplorer.Api.Features.Accounts;
using NeighbourhoodExplorer.Api.Features.Trending.Contracts;
using NeighbourhoodExplorer.Api.Http;

namespace NeighbourhoodExplorer.Api.Features.Trending;

public static class TrendingEndpoints
{
    private const string NeighborhoodTargetType = "neighborhood";
    private const int DefaultLimit = 50;
    private const int MaximumLimit = 200;

    public static IEndpointRouteBuilder MapTrendingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/v1/trending", ReadTrendingAsync);
        return endpoints;
    }

    private static async Task<IResult> ReadTrendingAsync(
        int? limit,
        DatabaseConnection databaseConnection,
        AccountsDbContext accountsDb,
        CancellationToken cancellationToken)
    {
        if (databaseConnection.DataSource is not { } dataSource)
        {
            return ApiProblems.DatabaseUnavailable();
        }

        var take = Math.Clamp(limit ?? DefaultLimit, 1, MaximumLimit);

        var reviewStats = await accountsDb.Reviews
            .AsNoTracking()
            .Where(review => review.TargetType == NeighborhoodTargetType && review.IsVisible)
            .GroupBy(review => review.TargetId)
            .Select(group => new
            {
                TargetId = group.Key,
                ReviewCount = group.Count(),
                RatingSum = group.Sum(review => review.Rating),
                LatestReviewAt = group.Max(review => review.UpdatedAt),
            })
            .ToListAsync(cancellationToken);

        var parsedById = new Dictionary<long, (int ReviewCount, int RatingSum, DateTimeOffset LatestReviewAt)>();
        foreach (var stat in reviewStats)
        {
            if (long.TryParse(stat.TargetId, NumberStyles.None, CultureInfo.InvariantCulture, out var id))
            {
                parsedById[id] = (stat.ReviewCount, stat.RatingSum, stat.LatestReviewAt);
            }
        }

        if (parsedById.Count == 0)
        {
            return Results.Ok(new TrendingResponse([], TrendingScoreCalculator.MethodVersion));
        }

        var neighborhoodIds = parsedById.Keys.ToArray();
        var candidates = new List<TrendingCandidate>(neighborhoodIds.Length);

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
            var id = reader.GetInt64(0);
            var stat = parsedById[id];
            candidates.Add(new TrendingCandidate(
                id,
                reader.GetString(1),
                reader.GetString(2),
                stat.ReviewCount,
                stat.RatingSum,
                stat.LatestReviewAt));
        }

        var ranked = TrendingScoreCalculator.Rank(candidates)
            .Take(take)
            .Select(item => new TrendingNeighborhoodResponse(
                item.NeighborhoodId,
                item.Name,
                item.DistrictName,
                item.ReviewCount,
                item.AverageRating,
                item.Score,
                item.LatestReviewAt))
            .ToList();

        return Results.Ok(new TrendingResponse(ranked, TrendingScoreCalculator.MethodVersion));
    }
}
