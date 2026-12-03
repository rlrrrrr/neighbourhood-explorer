using NeighbourhoodExplorer.Api.Features.Geography;
using NeighbourhoodExplorer.Api.Features.Judgments;

namespace NeighbourhoodExplorer.Api.Features.Chat;

public sealed record ChatTurnValidation(ChatTurnInput? Input, string? ErrorCode, string? ErrorDetail)
{
    public bool IsValid => Input is not null;

    public static ChatTurnValidation Valid(ChatTurnInput input) => new(input, null, null);

    public static ChatTurnValidation Invalid(string code, string detail) => new(null, code, detail);
}

public static class ChatTurnValidator
{
    public const int MaximumMessageLength = 500;

    private static readonly HashSet<string> SupportedLocales = ["fr", "en", "tr"];

    public static ChatTurnValidation Validate(ChatTurnRequest? request)
    {
        if (request?.CityId is not { } cityId || !PlateCode.TryCreate(cityId, out _))
        {
            return ChatTurnValidation.Invalid(
                "invalid_city",
                "Indique une province valide (code de plaque entre 1 et 81).");
        }

        var message = request.Message?.Trim() ?? "";
        if (message.Length < 3)
        {
            return ChatTurnValidation.Invalid(
                "invalid_text",
                "Décris le quartier recherché en quelques mots.");
        }

        if (message.Length > MaximumMessageLength)
        {
            return ChatTurnValidation.Invalid(
                "invalid_text",
                $"Le message dépasse {MaximumMessageLength} caractères.");
        }

        var locale = NormalizeLocale(request.Locale);
        return ChatTurnValidation.Valid(new ChatTurnInput(cityId, message, locale));
    }

    public static string NormalizeLocale(string? locale)
    {
        if (string.IsNullOrWhiteSpace(locale))
        {
            return "fr";
        }

        var primary = TextNormalizer
            .Normalize(locale)
            .Split('-', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .FirstOrDefault();

        return primary is not null && SupportedLocales.Contains(primary) ? primary : "fr";
    }
}
