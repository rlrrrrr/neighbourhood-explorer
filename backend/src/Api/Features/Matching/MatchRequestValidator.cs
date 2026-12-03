namespace NeighbourhoodExplorer.Api.Features.Matching;

public static class MatchRequestValidator
{
    public const int DefaultLimit = 20;

    public const int MaxLimit = 100;

    public const int MaxPreferences = 20;

    public static MatchValidationResult Validate(MatchRequest? request)
    {
        if (request is null)
        {
            return MatchValidationResult.Invalid(
                "invalid_request",
                "Le corps de la requête est requis.");
        }

        var preferences = request.Preferences ?? [];
        if (preferences.Count == 0 && request.Reference is null)
        {
            return MatchValidationResult.Invalid(
                "preferences_required",
                "Au moins une préférence ou un quartier de référence est requis.");
        }

        if (preferences.Count > MaxPreferences)
        {
            return MatchValidationResult.Invalid(
                "too_many_preferences",
                $"Au plus {MaxPreferences} préférences sont acceptées.");
        }

        var parsedPreferences = new List<MatchPreference>(preferences.Count);
        var metricKeys = new HashSet<string>(StringComparer.Ordinal);

        foreach (var preference in preferences)
        {
            if (preference is null)
            {
                return MatchValidationResult.Invalid(
                    "invalid_preference",
                    "Une préférence ne peut pas être nulle.");
            }

            var metricKey = preference.MetricKey?.Trim();
            if (string.IsNullOrEmpty(metricKey))
            {
                return MatchValidationResult.Invalid(
                    "invalid_preference",
                    "Chaque préférence doit porter une clé de métrique.");
            }

            if (!metricKeys.Add(metricKey))
            {
                return MatchValidationResult.Invalid(
                    "duplicate_metric",
                    $"La métrique {metricKey} est présente plusieurs fois.");
            }

            if (!double.IsFinite(preference.Weight) || preference.Weight is < 0 or > 1)
            {
                return MatchValidationResult.Invalid(
                    "invalid_weight",
                    $"Le poids de {metricKey} doit être compris entre 0 et 1.");
            }

            if (!MatchTargetParser.TryParse(preference.Target, out var target))
            {
                return MatchValidationResult.Invalid(
                    "invalid_target",
                    $"La cible de {metricKey} doit valoir high, low ou any.");
            }

            parsedPreferences.Add(new MatchPreference(metricKey, preference.Weight, target));
        }

        var reference = ValidateReference(request.Reference);
        if (reference.ErrorCode is not null)
        {
            return MatchValidationResult.Invalid(reference.ErrorCode, reference.ErrorDetail!);
        }

        if (reference.Criteria is null
            && !parsedPreferences.Any(
                preference => preference.Target != MatchTarget.Any && preference.Weight > 0))
        {
            return MatchValidationResult.Invalid(
                "no_scorable_preference",
                "Au moins une préférence doit avoir une cible high ou low et un poids positif.");
        }

        var limit = request.Limit ?? DefaultLimit;
        if (limit is < 1 or > MaxLimit)
        {
            return MatchValidationResult.Invalid(
                "invalid_limit",
                $"La limite doit être comprise entre 1 et {MaxLimit}.");
        }

        return MatchValidationResult.Valid(new MatchCriteria(parsedPreferences, limit, reference.Criteria));
    }

    private static ReferenceValidationResult ValidateReference(MatchReferenceRequest? request)
    {
        if (request is null)
        {
            return ReferenceValidationResult.Valid(null);
        }

        if (request.NeighborhoodId is not { } neighborhoodId || neighborhoodId <= 0)
        {
            return ReferenceValidationResult.Invalid(
                "invalid_reference",
                "Le quartier de référence doit porter un identifiant positif.");
        }

        var adjustments = new Dictionary<string, ReferenceAdjustment>(StringComparer.Ordinal);
        if (request.Adjustments is { } adjustmentRequests)
        {
            if (adjustmentRequests.Count > MaxPreferences)
            {
                return ReferenceValidationResult.Invalid(
                    "too_many_adjustments",
                    $"Au plus {MaxPreferences} ajustements sont acceptés.");
            }

            foreach (var adjustmentRequest in adjustmentRequests)
            {
                if (adjustmentRequest is null)
                {
                    return ReferenceValidationResult.Invalid(
                        "invalid_adjustment",
                        "Un ajustement ne peut pas être nul.");
                }

                var metricKey = adjustmentRequest.MetricKey?.Trim();
                if (string.IsNullOrEmpty(metricKey))
                {
                    return ReferenceValidationResult.Invalid(
                        "invalid_adjustment",
                        "Chaque ajustement doit porter une clé de métrique.");
                }

                if (!ReferenceAdjustmentParser.TryParse(adjustmentRequest.Adjustment, out var adjustment))
                {
                    return ReferenceValidationResult.Invalid(
                        "invalid_adjustment",
                        $"L'ajustement de {metricKey} doit valoir same, more ou less.");
                }

                if (!adjustments.TryAdd(metricKey, adjustment))
                {
                    return ReferenceValidationResult.Invalid(
                        "duplicate_adjustment",
                        $"La métrique {metricKey} est ajustée plusieurs fois.");
                }
            }
        }

        return ReferenceValidationResult.Valid(
            new MatchReferenceCriteria(neighborhoodId, adjustments));
    }

    private sealed record ReferenceValidationResult(
        MatchReferenceCriteria? Criteria,
        string? ErrorCode,
        string? ErrorDetail)
    {
        public static ReferenceValidationResult Valid(MatchReferenceCriteria? criteria) =>
            new(criteria, null, null);

        public static ReferenceValidationResult Invalid(string code, string detail) =>
            new(null, code, detail);
    }
}
