using NeighbourhoodExplorer.Api.Features.Reviews.Contracts;

namespace NeighbourhoodExplorer.Api.Features.Reviews;

public sealed record ValidatedReviewInput(int Rating, string[] Tags, string Body);

public static class ReviewInputValidator
{
    public const int MinRating = 1;
    public const int MaxRating = 5;
    public const int MaxBodyLength = 280;
    public const int MaxTagCount = 3;
    public const int MaxTagLength = 64;

    public static (ValidatedReviewInput? Value, string[] Errors) Validate(UpsertReviewRequest request)
    {
        var errors = new List<string>();

        if (request.Rating is < MinRating or > MaxRating)
        {
            errors.Add("rating_invalid");
        }

        var body = (request.Body ?? string.Empty).Trim();
        if (body.Length is < 1 or > MaxBodyLength)
        {
            errors.Add("body_invalid");
        }

        var normalizedTags = new List<string>();
        if (request.Tags is not null)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var rawTag in request.Tags)
            {
                var trimmed = (rawTag ?? string.Empty).Trim();
                if (trimmed.Length == 0)
                {
                    continue;
                }

                if (trimmed.Length > MaxTagLength)
                {
                    errors.Add("tag_too_long");
                    break;
                }

                if (seen.Add(trimmed))
                {
                    normalizedTags.Add(trimmed);
                }
            }
        }

        if (normalizedTags.Count > MaxTagCount)
        {
            errors.Add("too_many_tags");
        }

        if (errors.Count > 0)
        {
            return (null, errors.ToArray());
        }

        return (new ValidatedReviewInput(request.Rating, normalizedTags.ToArray(), body), []);
    }
}
