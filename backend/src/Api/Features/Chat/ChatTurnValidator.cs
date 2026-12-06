using NeighbourhoodExplorer.Api.Features.Geography;
using NeighbourhoodExplorer.Api.Features.PreferenceParsing;
using NeighbourhoodExplorer.Api.Http;

namespace NeighbourhoodExplorer.Api.Features.Chat;

public static class ChatTurnValidator
{
    public const int MaximumTextLength = 500;

    public const int MaximumClientRequestIdLength = 100;

    private static readonly HashSet<string> SupportedLocales = ["fr", "en", "tr"];

    public static ValidationResult<ChatTurnInput> Validate(ChatTurnRequest? request)
    {
        if (request is null)
        {
            return ValidationResult<ChatTurnInput>.Invalid("invalid_request", "La demande est vide.");
        }

        if (!TryReadSessionId(request.SessionId, out var sessionId))
        {
            return ValidationResult<ChatTurnInput>.Invalid(
                "invalid_session",
                "sessionId doit être un UUID.");
        }

        if (request.MapContext is not { } mapContext
            || mapContext.Additional is { Count: > 0 })
        {
            return ValidationResult<ChatTurnInput>.Invalid(
                "invalid_map_context",
                "mapContext accepte uniquement la clé cityId.");
        }

        if (mapContext.CityId is not { } cityId || !PlateCode.TryCreate(cityId, out _))
        {
            return ValidationResult<ChatTurnInput>.Invalid(
                "invalid_city",
                "Indique une province valide (code de plaque entre 1 et 81).");
        }

        var text = request.Text?.Trim() ?? "";
        if (text.Length < 3)
        {
            return ValidationResult<ChatTurnInput>.Invalid(
                "invalid_text",
                "Décris le quartier recherché en quelques mots.");
        }

        if (text.Length > MaximumTextLength)
        {
            return ValidationResult<ChatTurnInput>.Invalid(
                "invalid_text",
                $"Le message dépasse {MaximumTextLength} caractères.");
        }

        var clientRequestId = string.IsNullOrWhiteSpace(request.ClientRequestId)
            ? null
            : request.ClientRequestId.Trim();

        if (clientRequestId is { Length: > MaximumClientRequestIdLength })
        {
            return ValidationResult<ChatTurnInput>.Invalid(
                "invalid_request_id",
                $"clientRequestId dépasse {MaximumClientRequestIdLength} caractères.");
        }

        var suggestionKey = string.IsNullOrWhiteSpace(request.SuggestionKey)
            ? null
            : SuggestionCatalog.Find(request.SuggestionKey)?.Key;

        if (!string.IsNullOrWhiteSpace(request.SuggestionKey) && suggestionKey is null)
        {
            return ValidationResult<ChatTurnInput>.Invalid(
                "invalid_suggestion",
                "La suggestion demandée n'existe pas.");
        }

        var locale = NormalizeLocale(request.Locale);

        return ValidationResult<ChatTurnInput>.Valid(
            new ChatTurnInput(sessionId, text, locale, cityId, clientRequestId, suggestionKey));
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

    private static bool TryReadSessionId(string? sessionId, out string normalized)
    {
        if (Guid.TryParse(sessionId, out var parsed))
        {
            normalized = parsed.ToString("D");
            return true;
        }

        normalized = "";
        return false;
    }
}
