using NeighbourhoodExplorer.Api.Features.Geography;
using NeighbourhoodExplorer.Api.Features.Matching;
using NeighbourhoodExplorer.Api.Features.Metrics;
using NeighbourhoodExplorer.Api.Features.PreferenceParsing;
using Npgsql;

namespace NeighbourhoodExplorer.Api.Features.Chat;

public sealed class ChatTurnPipeline(
    DatabaseConnection database,
    IJudgmentModel judgmentModel,
    AiAvailability availability,
    SessionMemoryStore sessions,
    ILogger<ChatTurnPipeline> logger)
{
    public async Task<ChatTurnOutcome> RunAsync(
        ChatTurnInput input,
        Action<ChatStage>? onStage,
        CancellationToken cancellationToken)
    {
        var dataSource = database.DataSource
            ?? throw new ChatPipelineException(
                "database_unavailable",
                "La base de données n'est pas joignable.");

        var (city, places) = await ReadCityAsync(dataSource, input, cancellationToken);

        if (input.SuggestionKey is { } suggestionKey
            && SuggestionCatalog.Find(suggestionKey) is { } suggestion)
        {
            return await RunSuggestionAsync(dataSource, city, places, input, suggestion, cancellationToken);
        }

        var exact = NeighborhoodNameMatcher.ResolveExact(places, input.Text);
        if (exact.Kind == ReferenceResolutionKind.Neighborhood)
        {
            return ChatTurnOutcomes.DirectPlace(input.Locale, exact.Candidates[0]);
        }

        if (exact.Kind == ReferenceResolutionKind.District)
        {
            return ChatTurnOutcomes.FitDistrict(input.Locale, exact.Candidates[0]);
        }

        if (exact.Kind == ReferenceResolutionKind.Ambiguous)
        {
            return ChatTurnOutcomes.Ask(input.Locale, "reference_ambiguous", exact.Candidates.Select(ChatTurnOutcomes.ToActionOption).ToList());
        }

        var previous = sessions.Previous(input.SessionId);
        var state = new JudgmentState(input.Text, input.Locale, previous);

        onStage?.Invoke(ChatStage.Gates);
        var gateAnswers = await JudgeAsync(
            state,
            GateQuestions(input.Locale, previous),
            cancellationToken);

        if (PreferenceAnswerInterpreter.GateProbability(gateAnswers, "gate__is_neighborhood_request")
            <= PreferenceThresholds.RejectRequestAt)
        {
            throw new ChatPipelineException(
                "not_a_neighborhood_request",
                "Ce message ne décrit pas un quartier où vivre.");
        }

        var intent = PreferenceAnswerInterpreter.ReadIntent(gateAnswers);
        if (intent == "other")
        {
            throw new ChatPipelineException(
                "not_a_neighborhood_request",
                "Ce message ne décrit pas un quartier où vivre.");
        }

        var values = await MatchReader.ReadNeighborhoodValuesAsync(
            dataSource,
            city.Id,
            MetricCatalog.Keys,
            cancellationToken);
        var polarities = await MetricsReader.ReadPolaritiesAsync(
            dataSource,
            MetricCatalog.Keys,
            cancellationToken);
        var metricKeys = AvailableMetricKeys(polarities);
        if (metricKeys.Count == 0)
        {
            throw new ChatPipelineException(
                "no_metrics",
                "Aucune métrique exploitable n'est disponible pour cette ville.");
        }

        var referenceProbability = PreferenceAnswerInterpreter.GateProbability(
            gateAnswers,
            "gate__mentions_reference");
        var referencePlace = ReferencePlaceResolver.Resolve(places, input.Text, referenceProbability);

        switch (referencePlace.Kind)
        {
            case ReferencePlaceKind.Ambiguous:
                return ChatTurnOutcomes.Ask(
                    input.Locale,
                    "reference_ambiguous",
                    referencePlace.Candidates.Select(ChatTurnOutcomes.ToActionOption).ToList());
            case ReferencePlaceKind.NotFound:
                return ChatTurnOutcomes.Ask(input.Locale, "reference_not_found", []);
        }

        onStage?.Invoke(ChatStage.Understanding);
        var understandingAnswers = await JudgeAsync(
            state,
            [.. PreferenceQuestionCatalog.Concepts(input.Locale),
                .. PreferenceQuestionCatalog.Explicit(input.Locale, metricKeys)],
            cancellationToken);

        var explicitAnswers = WithPrefix(understandingAnswers, "explicit__");
        var gatedMetricKeys = PreferenceAnswerInterpreter.ExplicitGateMetrics(explicitAnswers, metricKeys);

        onStage?.Invoke(ChatStage.Wish);
        var wishAndAdjustmentAnswers = await JudgeAsync(
            state,
            WishAndAdjustmentQuestions(
                input.Locale,
                gatedMetricKeys,
                referencePlace.Kind == ReferencePlaceKind.None ? [] : metricKeys),
            cancellationToken,
            tolerateFailure: true);

        var read = PreferenceAnswerInterpreter.Interpret(
            new PreferenceInterpretationRequest(
                gateAnswers,
                WithPrefix(understandingAnswers, "concept__"),
                explicitAnswers,
                WithPrefix(wishAndAdjustmentAnswers, "wish__"),
                metricKeys));

        var preferences = read.Preferences.ToList();
        var scoringValues = values;
        ChatReference? reference = null;

        if (referencePlace.Kind == ReferencePlaceKind.Neighborhood
            && referencePlace.Place is { } referenceNeighborhood)
        {
            var referenceValues = values
                .FirstOrDefault(neighborhood => neighborhood.NeighborhoodId == referenceNeighborhood.Id)
                ?.NormalizedValues;

            if (referenceValues is not null)
            {
                preferences.AddRange(ReferenceCriteriaBuilder.Build(
                    new ReferenceCriteriaRequest(
                        preferences,
                        referenceValues,
                        ReadAdjustments(wishAndAdjustmentAnswers, metricKeys))));
            }

            reference = new ChatReference(
                referenceNeighborhood.Id,
                referenceNeighborhood.Name,
                referenceNeighborhood.DistrictName,
                "neighborhood",
                "own");
        }
        else if (referencePlace.Kind == ReferencePlaceKind.District
            && referencePlace.Place is { } referenceDistrict)
        {
            var districtValues = values
                .Where(neighborhood => neighborhood.NeighborhoodId != 0
                    && places.Neighborhoods.Any(place =>
                        place.Id == neighborhood.NeighborhoodId
                        && place.DistrictId == referenceDistrict.Id))
                .ToList();
            var populations = await NeighborhoodPopulationReader.ReadAsync(
                dataSource,
                referenceDistrict.Id,
                cancellationToken);
            var profile = DistrictReferenceProfile.Compute(districtValues, populations);

            if (profile.Count > 0)
            {
                preferences.AddRange(ReferenceCriteriaBuilder.Build(
                    new ReferenceCriteriaRequest(
                        preferences,
                        profile,
                        ReadAdjustments(wishAndAdjustmentAnswers, metricKeys))));
                scoringValues = values
                    .Where(neighborhood => !places.Neighborhoods.Any(place =>
                        place.Id == neighborhood.NeighborhoodId
                        && place.DistrictId == referenceDistrict.Id))
                    .ToList();
            }

            reference = new ChatReference(
                null,
                referenceDistrict.Name,
                null,
                "district",
                "district_weighted_mean");
        }

        preferences = preferences
            .OrderByDescending(preference => preference.Weight)
            .ThenBy(preference => preference.MetricKey, StringComparer.Ordinal)
            .Take(PreferenceThresholds.MaxCriteria)
            .ToList();

        onStage?.Invoke(ChatStage.Matching);
        var ranking = NeighborhoodScoreCalculator.ScoreNeighborhoods(
            new NeighborhoodScoreRequest(
                preferences,
                scoringValues,
                PreferenceThresholds.MaxMatches,
                referencePlace.Place?.Id is { } referenceId
                    && referencePlace.Kind == ReferencePlaceKind.Neighborhood
                        ? referenceId
                        : null));

        var matches = ranking.Results
            .Select(result => ChatTurnOutcomes.ToMatch(result, places))
            .OfType<ChatMatch>()
            .ToList();

        var coverage = new ChatCoverage(
            read.ApproximatedConcepts,
            read.UncertainMetrics
                .Select(metricKey => new ChatClarification(metricKey))
                .ToList(),
            read.ConflictingMetrics,
            read.MentionsUnsupportedPrice ? [new ChatNotCovered("price")] : []);

        var actions = ChatTurnOutcomes.BuildActions(read, preferences, matches, intent);

        var message = matches.Count > 0
            ? ChatMessageComposer.ForMatches(input.Locale, preferences, read.ApproximatedConcepts)
            : ChatMessageComposer.ForNoMatches(input.Locale);

        if (reference is { Level: "district" })
        {
            message = $"{message} {ChatMessageComposer.ForDistrictReference(input.Locale, reference.Name)}";
        }

        logger.LogInformation(
            "Chat turn decided: intent={Intent} gates={IsNeighborhoodRequest:F2}/{MentionsReference:F2}/{MentionsPrice:F2} criteria={@Criteria} matches={MatchCount} reference={ReferenceLevel} approximated={Approximated} uncertain={Uncertain} conflicts={Conflicts} unsupportedPrice={UnsupportedPrice}",
            intent ?? "first_turn",
            PreferenceAnswerInterpreter.GateProbability(gateAnswers, "gate__is_neighborhood_request"),
            referenceProbability,
            PreferenceAnswerInterpreter.GateProbability(gateAnswers, "gate__mentions_unsupported_price"),
            preferences
                .Select(preference => new
                {
                    preference.MetricKey,
                    preference.Weight,
                    Target = preference.Target.ToString(),
                    preference.Source,
                })
                .ToList(),
            matches.Count,
            reference?.Level ?? "none",
            coverage.Approximated,
            coverage.Uncertain.Select(clarification => clarification.MetricKey).ToList(),
            coverage.Conflicts,
            coverage.NotCovered.Count > 0);

        return new ChatTurnOutcome(
            new ChatTurnResult(
                message,
                actions,
                matches,
                reference,
                coverage,
                PreferenceThresholds.MethodVersion),
            ChatTurnOutcomes.Understood(preferences));
    }

    private async Task<ChatTurnOutcome> RunSuggestionAsync(
        NpgsqlDataSource dataSource,
        CityReference city,
        ChatPlaces places,
        ChatTurnInput input,
        SuggestionDefinition suggestion,
        CancellationToken cancellationToken)
    {
        var values = await MatchReader.ReadNeighborhoodValuesAsync(
            dataSource,
            city.Id,
            MetricCatalog.Keys,
            cancellationToken);

        var ranking = NeighborhoodScoreCalculator.ScoreNeighborhoods(
            new NeighborhoodScoreRequest(
                suggestion.Preferences,
                values,
                PreferenceThresholds.MaxMatches));

        var matches = ranking.Results
            .Select(result => ChatTurnOutcomes.ToMatch(result, places))
            .OfType<ChatMatch>()
            .ToList();

        var coverage = new ChatCoverage(suggestion.ApproximatedConcepts, [], [], []);
        IReadOnlyList<ChatAction> actions = matches.Count > 0 ? [ChatAction.ShowMatches()] : [];

        logger.LogInformation(
            "Chat turn used a predefined suggestion: suggestion={SuggestionKey} matches={MatchCount} approximated={Approximated}",
            suggestion.Key,
            matches.Count,
            coverage.Approximated);

        return new ChatTurnOutcome(
            new ChatTurnResult(
                ChatMessageComposer.ForSuggestion(
                    input.Locale,
                    suggestion.Message(input.Locale),
                    matches.Count),
                actions,
                matches,
                null,
                coverage,
                PreferenceThresholds.MethodVersion),
            ChatTurnOutcomes.Understood(suggestion.Preferences));
    }

    private async Task<(CityReference City, ChatPlaces Places)> ReadCityAsync(
        NpgsqlDataSource dataSource,
        ChatTurnInput input,
        CancellationToken cancellationToken)
    {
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
        return (city, places);
    }

    private static IReadOnlyList<JudgmentQuestion> GateQuestions(
        string locale,
        IReadOnlyList<UnderstoodCriterion>? previous)
    {
        var questions = PreferenceQuestionCatalog.Gates(locale).ToList();
        if (previous is { Count: > 0 })
        {
            questions.Add(PreferenceQuestionCatalog.Intent(locale));
        }

        return questions;
    }

    private static IReadOnlyList<JudgmentQuestion> WishAndAdjustmentQuestions(
        string locale,
        IReadOnlyList<string> gatedMetricKeys,
        IReadOnlyList<string> adjustmentMetricKeys)
    {
        var questions = new List<JudgmentQuestion>();
        questions.AddRange(PreferenceQuestionCatalog.Wishes(locale, gatedMetricKeys));
        questions.AddRange(PreferenceQuestionCatalog.Adjustments(locale, adjustmentMetricKeys));
        return questions;
    }

    private async Task<IReadOnlyDictionary<string, JudgmentAnswer>> JudgeAsync(
        JudgmentState state,
        IReadOnlyList<JudgmentQuestion> questions,
        CancellationToken cancellationToken,
        bool tolerateFailure = false)
    {
        var answers = new Dictionary<string, JudgmentAnswer>(StringComparer.Ordinal);

        foreach (var chunk in questions.Chunk(PreferenceThresholds.MaxQuestionsPerRequest))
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
                if (exception.Code == "ai_unauthorized")
                {
                    availability.MarkUnauthorized();
                    throw new ChatPipelineException("ai_unavailable", exception.Message);
                }

                if (tolerateFailure)
                {
                    logger.LogWarning(
                        "Judgment request failed after {AnswerCount} answers; continuing with the criteria already understood ({Code})",
                        answers.Count,
                        exception.Code);
                    return answers;
                }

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
                && choice.Probability >= PreferenceThresholds.ReferenceAdjustment
                && ReferenceAdjustmentParser.TryParse(choice.Choice, out var adjustment)
                && adjustment != ReferenceAdjustment.Same)
            {
                adjustments[metricKey] = adjustment;
            }
        }

        return adjustments;
    }
}
