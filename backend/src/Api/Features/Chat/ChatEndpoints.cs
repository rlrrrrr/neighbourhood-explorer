using NeighbourhoodExplorer.Api.Features.PreferenceParsing;
using NeighbourhoodExplorer.Api.Http;

namespace NeighbourhoodExplorer.Api.Features.Chat;

public static class ChatEndpoints
{
    public static IEndpointRouteBuilder MapChatEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/v1/chat/turn", SubmitAsync);
        endpoints.MapGet("/api/v1/ai/jobs/{jobId}", ReadJob);
        endpoints.MapDelete("/api/v1/ai/jobs/{jobId}", CancelJob);
        return endpoints;
    }

    private static IResult SubmitAsync(
        ChatTurnRequest? request,
        AiOptions options,
        AiAvailability availability,
        DatabaseConnection database,
        AiJobStore store,
        AiJobQueue queue)
    {
        var validation = ChatTurnValidator.Validate(request);
        if (!validation.IsValid)
        {
            return validation.ErrorCode == "invalid_text"
                ? ApiProblems.UnprocessableEntity(validation.ErrorCode, validation.ErrorDetail!)
                : ApiProblems.BadRequest(validation.ErrorCode!, validation.ErrorDetail!);
        }

        var input = validation.Value!;
        var usesSuggestion = input.SuggestionKey is not null;

        if (!options.Enabled && !usesSuggestion)
        {
            return ApiProblems.ServiceUnavailable(
                "ai_disabled",
                "Le chat est désactivé sur cette instance.");
        }

        if (!usesSuggestion && availability.IsBlocked)
        {
            return ApiProblems.ServiceUnavailable(
                "ai_unavailable",
                "Le modèle n'est pas joignable pour le moment.");
        }

        if (database.DataSource is null)
        {
            return ApiProblems.DatabaseUnavailable();
        }

        if (input.ClientRequestId is { } clientRequestId
            && store.FindByClientRequestId(clientRequestId) is { } existing)
        {
            return existing.Snapshot().Status is AiJobStatus.Queued or AiJobStatus.Running
                ? Accepted(store, existing)
                : Results.Ok(ToResponse(store, existing));
        }

        if (!store.TryCreate(input, out var job, out var activeJobId))
        {
            return ApiProblems.Conflict(
                "job_already_running",
                "Une analyse est déjà en cours ; suis la tâche active ou annule-la.",
                activeJobId!);
        }

        if (!queue.TryEnqueue(job!))
        {
            store.Remove(job!.JobId);
            return ApiProblems.ServiceUnavailable(
                "ai_busy",
                "Trop de demandes sont déjà en attente ; réessaie dans un instant.");
        }

        return Accepted(store, job!);
    }

    private static IResult Accepted(AiJobStore store, AiJob job)
    {
        var snapshot = job.Snapshot();
        return Results.Accepted(
            $"/api/v1/ai/jobs/{job.JobId}",
            new ChatTurnAcceptedResponse(
                job.JobId,
                snapshot.Status.ToWire(),
                store.QueuePosition(job)));
    }

    private static IResult ReadJob(
        string jobId,
        HttpContext context,
        AiJobStore store,
        SessionMemoryStore sessions,
        TimeProvider timeProvider)
    {
        context.Response.Headers.CacheControl = "no-store";
        var now = timeProvider.GetUtcNow();
        store.Prune(now);
        sessions.Prune(now);

        var job = store.Find(jobId);
        if (job is null)
        {
            return ApiProblems.NotFound(
                "job_not_found",
                $"Aucune tâche ne correspond à {jobId}.");
        }

        return Results.Ok(ToResponse(store, job));
    }

    private static AiJobResponse ToResponse(AiJobStore store, AiJob job)
    {
        var snapshot = job.Snapshot();
        return new AiJobResponse(
            snapshot.JobId,
            snapshot.Status.ToWire(),
            snapshot.Stage?.ToWire(),
            store.QueuePosition(job),
            snapshot.Result,
            snapshot.Error);
    }

    private static IResult CancelJob(string jobId, AiJobStore store)
    {
        var job = store.Find(jobId);
        if (job is null)
        {
            return ApiProblems.NotFound(
                "job_not_found",
                $"Aucune tâche ne correspond à {jobId}.");
        }

        job.MarkCancelled();
        return Results.NoContent();
    }
}
