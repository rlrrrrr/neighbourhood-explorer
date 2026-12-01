using System.Globalization;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using NeighbourhoodExplorer.Api.Features.Accounts;
using NeighbourhoodExplorer.Api.Features.Reviews.Contracts;
using NeighbourhoodExplorer.Api.Http;

namespace NeighbourhoodExplorer.Api.Features.Reviews;

public sealed class ReviewsEndpointsLog;

public static class ReviewsEndpoints
{
    private const string NeighborhoodTargetType = "neighborhood";
    private const string AnonymousDisplayName = "Anonyme";

    public static IEndpointRouteBuilder MapReviewsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var reviews = endpoints.MapGroup("/api/v1/neighborhoods/{id:long}/reviews");

        reviews.MapGet("/", ListNeighborhoodReviewsAsync);
        reviews.MapPut("/", UpsertNeighborhoodReviewAsync)
            .RequireAuthorization()
            .AddEndpointFilter<AntiforgeryFilter>();
        reviews.MapDelete("/{reviewId:long}", DeleteNeighborhoodReviewAsync)
            .RequireAuthorization()
            .AddEndpointFilter<AntiforgeryFilter>();

        endpoints
            .MapGroup("/api/v1/admin")
            .RequireAuthorization(policy => policy.RequireRole(AdminAccounts.RoleName))
            .MapDelete("/reviews/{reviewId:long}", AdminDeleteReviewAsync)
            .AddEndpointFilter<AntiforgeryFilter>();

        return endpoints;
    }

    private static async Task<IResult> ListNeighborhoodReviewsAsync(
        long id,
        ClaimsPrincipal principal,
        AccountsDbContext database,
        ITargetCatalog targetCatalog,
        CancellationToken cancellationToken)
    {
        var targetId = id.ToString(CultureInfo.InvariantCulture);
        var target = await targetCatalog.FindAsync(
            new FavoriteTargetKey(NeighborhoodTargetType, targetId),
            cancellationToken);
        if (target is null)
        {
            return ApiProblems.NotFound(
                "neighborhood_not_found",
                $"Aucun quartier ne correspond à l'identifiant {id}.");
        }

        var currentUserId = principal.FindFirstValue(ClaimTypes.NameIdentifier);

        var rows = await (
            from review in database.Reviews.AsNoTracking()
            where review.TargetType == NeighborhoodTargetType
                && review.TargetId == targetId
                && review.IsVisible
            join profile in database.UserProfiles.AsNoTracking()
                on review.UserId equals profile.UserId into profiles
            from profile in profiles.DefaultIfEmpty()
            orderby review.UpdatedAt descending, review.Id descending
            select new
            {
                Review = review,
                DisplayName = profile != null && profile.DeletedAt == null
                    ? profile.DisplayName
                    : AnonymousDisplayName,
            })
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(row => new ReviewResponse(
                row.Review.Id,
                row.Review.TargetId,
                row.DisplayName,
                row.Review.Rating,
                row.Review.Tags,
                row.Review.Body,
                row.Review.CreatedAt,
                row.Review.UpdatedAt,
                currentUserId is not null && string.Equals(row.Review.UserId, currentUserId, StringComparison.Ordinal)))
            .ToList();

        double? averageRating = items.Count == 0
            ? null
            : Math.Round(items.Average(item => item.Rating), 2, MidpointRounding.AwayFromZero);

        return Results.Ok(new NeighborhoodReviewsResponse(
            targetId,
            items.Count,
            averageRating,
            items));
    }

    private static async Task<IResult> UpsertNeighborhoodReviewAsync(
        long id,
        UpsertReviewRequest request,
        ClaimsPrincipal principal,
        AccountsDbContext database,
        ITargetCatalog targetCatalog,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return AccountErrors.NotAuthenticated();
        }

        var targetId = id.ToString(CultureInfo.InvariantCulture);
        var target = await targetCatalog.FindAsync(
            new FavoriteTargetKey(NeighborhoodTargetType, targetId),
            cancellationToken);
        if (target is null)
        {
            return ApiProblems.NotFound(
                "neighborhood_not_found",
                $"Aucun quartier ne correspond à l'identifiant {id}.");
        }

        var (validated, errors) = ReviewInputValidator.Validate(request);
        if (validated is null)
        {
            return AccountErrors.Validation(errors);
        }

        var now = timeProvider.GetUtcNow();
        var existing = await database.Reviews
            .FirstOrDefaultAsync(
                review => review.UserId == userId
                    && review.TargetType == NeighborhoodTargetType
                    && review.TargetId == targetId,
                cancellationToken);

        if (existing is null)
        {
            existing = new Review
            {
                UserId = userId,
                TargetType = NeighborhoodTargetType,
                TargetId = targetId,
                Rating = validated.Rating,
                Tags = validated.Tags,
                Body = validated.Body,
                IsVisible = true,
                CreatedAt = now,
                UpdatedAt = now,
            };
            database.Reviews.Add(existing);
        }
        else
        {
            existing.Rating = validated.Rating;
            existing.Tags = validated.Tags;
            existing.Body = validated.Body;
            existing.IsVisible = true;
            existing.UpdatedAt = now;
        }

        await database.SaveChangesAsync(cancellationToken);

        var displayName = await database.UserProfiles
            .AsNoTracking()
            .Where(profile => profile.UserId == userId && profile.DeletedAt == null)
            .Select(profile => profile.DisplayName)
            .FirstOrDefaultAsync(cancellationToken) ?? AnonymousDisplayName;

        return Results.Ok(new ReviewResponse(
            existing.Id,
            existing.TargetId,
            displayName,
            existing.Rating,
            existing.Tags,
            existing.Body,
            existing.CreatedAt,
            existing.UpdatedAt,
            IsMine: true));
    }

    private static async Task<IResult> DeleteNeighborhoodReviewAsync(
        long id,
        long reviewId,
        ClaimsPrincipal principal,
        AccountsDbContext database,
        ILogger<ReviewsEndpointsLog> logger,
        CancellationToken cancellationToken)
    {
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return AccountErrors.NotAuthenticated();
        }

        var targetId = id.ToString(CultureInfo.InvariantCulture);
        var review = await database.Reviews
            .FirstOrDefaultAsync(
                candidate => candidate.Id == reviewId
                    && candidate.TargetType == NeighborhoodTargetType
                    && candidate.TargetId == targetId,
                cancellationToken);

        if (review is null)
        {
            return ApiProblems.NotFound(
                "review_not_found",
                $"Aucun avis ne correspond à l'identifiant {reviewId}.");
        }

        var isAdmin = principal.IsInRole(AdminAccounts.RoleName);
        if (!string.Equals(review.UserId, userId, StringComparison.Ordinal) && !isAdmin)
        {
            return Results.Forbid();
        }

        database.Reviews.Remove(review);
        await database.SaveChangesAsync(cancellationToken);

        if (isAdmin && !string.Equals(review.UserId, userId, StringComparison.Ordinal))
        {
            logger.LogInformation(
                "Administrator {AdminUserId} removed review {ReviewId} on neighborhood {TargetId}",
                userId,
                reviewId,
                targetId);
        }

        return Results.NoContent();
    }

    private static async Task<IResult> AdminDeleteReviewAsync(
        long reviewId,
        ClaimsPrincipal principal,
        AccountsDbContext database,
        ILogger<ReviewsEndpointsLog> logger,
        CancellationToken cancellationToken)
    {
        var adminUserId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        var review = await database.Reviews
            .FirstOrDefaultAsync(candidate => candidate.Id == reviewId, cancellationToken);

        if (review is null)
        {
            return ApiProblems.NotFound(
                "review_not_found",
                $"Aucun avis ne correspond à l'identifiant {reviewId}.");
        }

        database.Reviews.Remove(review);
        await database.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Administrator {AdminUserId} removed review {ReviewId} on {TargetType}/{TargetId}",
            adminUserId,
            reviewId,
            review.TargetType,
            review.TargetId);

        return Results.NoContent();
    }
}
