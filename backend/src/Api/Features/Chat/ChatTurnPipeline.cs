using NeighbourhoodExplorer.Api.Features.Geography;
using NeighbourhoodExplorer.Api.Features.Judgments;
using NeighbourhoodExplorer.Api.Features.Matching;
using NeighbourhoodExplorer.Api.Features.Metrics;
using Npgsql;

namespace NeighbourhoodExplorer.Api.Features.Chat;

public sealed class ChatTurnPipeline(
    DatabaseConnection database,
    IJudgmentModel judgmentModel,
    AiAvailability availability,
    ILogger<ChatTurnPipeline> logger)
{
    private static readonly ChatCoverage EmptyCoverage = new([], [], [], []);

    public async Task<ChatTurnResult> RunAsync(
        ChatTurnInput input,
        Action<ChatStage>? onStage,
        CancellationToken cancellationToken)
    {
        if (database.DataSource is not { } dataSource)
        {
            throw new ChatPipelineException(
                "database_unavailable",
                "La base de données n'est pas joignable.");
        }

        if (!PlateCode.TryCreate(input.CityId, out var plateCode))
        {
            throw new ChatPipelineException(
                "invalid_city",
                $"Aucun code de province valide ne correspond à {input.CityId}.");
        }

        var city = await CityReader.FindByPlateCodeAsync(dataSource, plateCode, cancellationToken)
            ?? throw new ChatPipelineException(
                "city_not_found",
                $"Aucune province ne correspond à official_code {plateCode.ToOfficialCode()}.");

        var places = await ChatPlaceReader.ReadAsync(dataSource, city.Id, cancellationToken);

        var exact = ReferenceResolver.ResolveExact(places, input.Message);
        if (exact.Kind == ReferenceResolutionKind.Neighborhood)
        {
            return DirectPlaceResult(exact.Candidates[0]);
        }

        if (exact.Kind == ReferenceResolutionKind.District)
        {
            return DistrictAskResult(places, exact.Candidates[0]);
        }

        if (exact.Kind == ReferenceResolutionKind.Ambiguous)
        {
            return AskResult(
                "reference_ambiguous",
                exact.Candidates.Select(ToActionOption).ToList());
        }

        onStage?.Invoke(ChatStage.Gates);
        var gateAnswers = await JudgeAsync(
            new JudgmentState(input.Message, input.Locale),
            JudgmentQuestionCatalog.Gates(input.Locale),
            cancellationToken);

        var valuesTask = MatchReader.ReadNeighborhoodValuesAsync(
            dataSource,
            city.Id,
            MetricCatalog.Keys,
            cancellationToken);
        var polaritiesTask = MetricsReader.ReadPolaritiesAsync(
            dataSource,
            MetricCatalog.Keys,
            cancellationToken);
        await Task.WhenAll(valuesTask, polaritiesTask);

        var values = await valuesTask;
        var polarities = await polaritiesTask;
        var metricKeys = AvailableMetricKeys(polarities);
        if (metricKeys.Count == 0)
        {
            throw new ChatPipelineException(
                "no_metrics",
                "Aucune métrique exploitable n'est disponible pour cette ville.");
        }

        var isNeighborhoodRequest = PreferenceReader.GateProbability(
            gateAnswers,
            "gate__is_neighborhood_request");
        if (isNeighborhoodRequest <= JudgmentThresholds.RejectRequestAt)
        {
            throw new ChatPipelineException(
                "not_neighborhood_request",
                "Ce message ne décrit pas un quartier où vivre.");
        }

        var referencePlace = ReferencePlaceResolver.Resolve(
            places,
            input.Message,
            PreferenceReader.GateProbability(gateAnswers, "gate__mentions_reference"));

        if (referencePlace.Kind == ReferencePlaceKind.District)
        {
            return DistrictAskResult(places, referencePlace.Place!);
        }

        if (referencePlace.Kind == ReferencePlaceKind.Ambiguous)
        {
            return AskResult(
                "reference_ambiguous",
                referencePlace.Candidates.Select(ToActionOption).ToList());
        }

        if (referencePlace.Kind == ReferencePlaceKind.NotFound)
        {
            return AskResult("reference_not_found", []);
        }

        var reference = referencePlace.Kind == ReferencePlaceKind.Neighborhood
            ? referencePlace.Place
            : null;

        onStage?.Invoke(ChatStage.Concepts);
        var conceptAndImportanceAnswers = await JudgeAsync(
            new JudgmentState(input.Message, input.Locale),
            [.. JudgmentQuestionCatalog.Concepts(input.Locale),
                .. JudgmentQuestionCatalog.Importance(input.Locale, metricKeys)],
            cancellationToken);

        onStage?.Invoke(ChatStage.Directions);
        var directionAnswers = await JudgeAsync(
            new JudgmentState(input.Message, input.Locale),
            JudgmentQuestionCatalog.Directions(input.Locale, metricKeys),
            cancellationToken);

        var adjustments = new Dictionary<string, ReferenceAdjustment>(StringComparer.Ordinal);
        if (reference is not null)
        {
            onStage?.Invoke(ChatStage.Adjustments);
            var adjustmentAnswers = await JudgeAsync(
                new JudgmentState(input.Message, input.Locale),
                JudgmentQuestionCatalog.Adjustments(input.Locale, metricKeys),
                cancellationToken);

            adjustments = ReadAdjustments(adjustmentAnswers, metricKeys);
        }

        var read = PreferenceReader.Read(new PreferenceReadRequest(
            gateAnswers,
            WithPrefix(conceptAndImportanceAnswers, "concept__"),
            WithPrefix(conceptAndImportanceAnswers, "importance__"),
            directionAnswers,
            polarities,
            metricKeys));

        var preferences = read.Preferences.ToList();
        if (reference is not null)
        {
            var referenceValues = values
                .FirstOrDefault(neighborhood => neighborhood.NeighborhoodId == reference.Id)
                ?.NormalizedValues;

            if (referenceValues is not null)
            {
                preferences.AddRange(ReferenceCriteriaBuilder.Build(
                    new ReferenceCriteriaRequest(preferences, referenceValues, adjustments)));
            }
        }

        onStage?.Invoke(ChatStage.Scoring);
        var ranking = NeighborhoodScoreCalculator.ScoreNeighborhoods(
            new NeighborhoodScoreRequest(
                preferences,
                values,
                JudgmentThresholds.MaxMatches,
                reference?.Id));

        var matches = ranking.Results
            .Select(result => ToMatch(result, places))
            .Where(match => match is not null)
            .Select(match => match!)
            .ToList();

        var actions = BuildActions(read, preferences, matches);
        var coverage = new ChatCoverage(
            read.ApproximatedConcepts,
            read.UncertainMetrics
                .Select(metricKey => new ChatClarification(metricKey))
                .ToList(),
            read.ConflictingMetrics,
            read.MentionsUnsupportedPrice ? ["price"] : []);

        logger.LogInformation(
            "Chat turn decided: gates={IsNeighborhoodRequest:F2}/{MentionsReference:F2}/{MentionsPrice:F2} criteria={@Criteria} matches={MatchCount} reference={HasReference} approximated={Approximated} uncertain={Uncertain} conflicts={Conflicts} unsupportedPrice={UnsupportedPrice}",
            PreferenceReader.GateProbability(gateAnswers, "gate__is_neighborhood_request"),
            PreferenceReader.GateProbability(gateAnswers, "gate__mentions_reference"),
            PreferenceReader.GateProbability(gateAnswers, "gate__mentions_unsupported_price"),
            preferences
                .Select(preference => new
                {
                    preference.MetricKey,
                    preference.Weight,
                    Target = preference.Target.ToString(),
                })
                .ToList(),
            matches.Count,
            reference is not null,
            coverage.Approximated,
            coverage.Uncertain.Select(clarification => clarification.MetricKey).ToList(),
            coverage.Conflicts,
            coverage.NotCovered.Count > 0);

        return new ChatTurnResult(
            matches,
            reference is null
                ? null
                : new ChatReference(
                    reference.Id,
                    reference.Name,
                    reference.DistrictName ?? "",
                    "own"),
            coverage,
            actions,
            JudgmentThresholds.MethodVersion);
    }

    private async Task<IReadOnlyDictionary<string, JudgmentAnswer>> JudgeAsync(
        JudgmentState state,
        IReadOnlyList<JudgmentQuestion> questions,
        CancellationToken cancellationToken)
    {
        var answers = new Dictionary<string, JudgmentAnswer>(StringComparer.Ordinal);

        foreach (var chunk in questions.Chunk(JudgmentThresholds.MaxJudgmentQuestions))
        {
            try
            {
                var batch = await judgmentModel.JudgeAsync(
                    new JudgmentRequest(state, chunk),
                    cancellationToken);

                foreach (var answer in batch)
                {
                    answers[answer.Key] = answer.Value;
                    logger.LogDebug(
                        "Judgment {QuestionId}: {Answer}",
                        answer.Key,
                        DescribeAnswer(answer.Value));
                }
            }
            catch (JudgmentModelException exception)
            {
                if (exception.Code is "ai_unavailable" or "ai_timeout" or "ai_busy")
                {
                    availability.MarkUnavailable();
                }

                throw new ChatPipelineException(exception.Code, exception.Message);
            }
        }

        availability.MarkReady();
        return answers;
    }

    private static string DescribeAnswer(JudgmentAnswer answer) => answer switch
    {
        YesNoAnswer yesNo => $"noul p={yesNo.Probability:F2}",
        ChoiceAnswer choice => $"choice {choice.Choice} p={choice.Probability:F2} conf={choice.Confidence:F2}",
        ScoreAnswer score => $"score e={score.Score:F2} conf={score.Confidence:F2}",
        _ => "unknown",
    };

    private static IReadOnlyList<string> AvailableMetricKeys(
        IReadOnlyDictionary<string, string> polarities) =>
        MetricCatalog.All
            .Select(metric => metric.Key)
            .Where(polarities.ContainsKey)
            .ToList();

    private static Dictionary<string, JudgmentAnswer> WithPrefix(
        IReadOnlyDictionary<string, JudgmentAnswer> answers,
        string prefix) =>
        answers
            .Where(answer => answer.Key.StartsWith(prefix, StringComparison.Ordinal))
            .ToDictionary(answer => answer.Key, answer => answer.Value, StringComparer.Ordinal);

    private static Dictionary<string, ReferenceAdjustment> ReadAdjustments(
        IReadOnlyDictionary<string, JudgmentAnswer> answers,
        IReadOnlyList<string> metricKeys)
    {
        var adjustments = new Dictionary<string, ReferenceAdjustment>(StringComparer.Ordinal);

        foreach (var metricKey in metricKeys)
        {
            if (answers.TryGetValue($"adjustment__{metricKey}", out var answer)
                && answer is ChoiceAnswer choice
                && ReferenceAdjustmentParser.TryParse(choice.Choice, out var adjustment))
            {
                adjustments[metricKey] = adjustment;
            }
        }

        return adjustments;
    }

    private static ChatMatch? ToMatch(
        NeighborhoodScoreResult result,
        ChatPlaces places)
    {
        var place = places.FindNeighborhood(result.NeighborhoodId);
        if (place is null)
        {
            return null;
        }

        return new ChatMatch(
            place.Id,
            place.Name,
            place.DistrictName ?? "",
            (int)Math.Round(result.Score * 100, MidpointRounding.AwayFromZero),
            result.IsPartial,
            result.Strengths
                .Select(metricKey => new ChatReason(metricKey, "positive"))
                .ToList(),
            result.Weaknesses
                .Select(metricKey => new ChatReason(metricKey, "negative"))
                .ToList());
    }

    private static IReadOnlyList<ChatAction> BuildActions(
        PreferenceReadResult read,
        IReadOnlyList<MatchPreference> preferences,
        IReadOnlyList<ChatMatch> matches)
    {
        var actions = new List<ChatAction>();

        if (preferences.Count == 0 || matches.Count == 0)
        {
            actions.Add(ChatAction.Ask("clarify"));
        }

        if (read.UncertainMetrics.Count > 0)
        {
            actions.Add(ChatAction.Ask("direction_uncertain", metricKeys: read.UncertainMetrics));
        }

        if (read.MentionsUnsupportedPrice)
        {
            actions.Add(ChatAction.Notice("unsupported_price"));
        }

        return actions;
    }

    private static ChatTurnResult DirectPlaceResult(ChatPlace place) =>
        new(
            [],
            null,
            EmptyCoverage,
            [ChatAction.Open(ToActionOption(place))],
            JudgmentThresholds.MethodVersion);

    private static ChatTurnResult DistrictAskResult(ChatPlaces places, ChatPlace district)
    {
        var neighborhoods = places.Neighborhoods
            .Where(place => place.DistrictId == district.Id)
            .OrderBy(place => place.Name, StringComparer.Ordinal)
            .Select(ToActionOption)
            .ToList();

        return AskResult(
            neighborhoods.Count == 0 ? "reference_not_found" : "reference_is_district",
            neighborhoods);
    }

    private static ChatTurnResult AskResult(
        string code,
        IReadOnlyList<ChatActionOption> options) =>
        new(
            [],
            null,
            EmptyCoverage,
            [ChatAction.Ask(code, options)],
            JudgmentThresholds.MethodVersion);

    private static ChatActionOption ToActionOption(ChatPlace place) =>
        new(place.Id, place.Name, place.DistrictName, place.Level);

    private enum ReferencePlaceKind
    {
        None,
        Neighborhood,
        District,
        Ambiguous,
        NotFound,
    }

    private sealed record ReferencePlace(
        ReferencePlaceKind Kind,
        ChatPlace? Place,
        IReadOnlyList<ChatPlace> Candidates)
    {
        public static readonly ReferencePlace None =
            new(ReferencePlaceKind.None, null, []);
    }

    private static class ReferencePlaceResolver
    {
        public static ReferencePlace Resolve(
            ChatPlaces places,
            string message,
            double referenceProbability)
        {
            if (referenceProbability < JudgmentThresholds.ReferencePossible)
            {
                return ReferencePlace.None;
            }

            var resolution = ReferenceResolver.Resolve(places, message);
            return resolution.Kind switch
            {
                ReferenceResolutionKind.Neighborhood => new ReferencePlace(
                    ReferencePlaceKind.Neighborhood,
                    resolution.Candidates[0],
                    resolution.Candidates),
                ReferenceResolutionKind.District => new ReferencePlace(
                    ReferencePlaceKind.District,
                    resolution.Candidates[0],
                    resolution.Candidates),
                ReferenceResolutionKind.Ambiguous => new ReferencePlace(
                    ReferencePlaceKind.Ambiguous,
                    null,
                    resolution.Candidates),
                _ when referenceProbability >= JudgmentThresholds.ReferenceCertain
                    => new ReferencePlace(ReferencePlaceKind.NotFound, null, []),
                _ => ReferencePlace.None,
            };
        }
    }
}
