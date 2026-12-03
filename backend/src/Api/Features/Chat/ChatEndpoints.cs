using NeighbourhoodExplorer.Api.Features.Judgments;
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
        DatabaseConnection database,
        AiJobStore store,
        AiJobQueue queue)
    {
        if (!options.Enabled)
        {
            return ApiProblems.ServiceUnavailable(
                "ai_disabled",
                "Le chat est désactivé sur cette instance.");
        }

        if (database.DataSource is null)
        {
            return ApiProblems.DatabaseUnavailable();
        }

        var validation = ChatTurnValidator.Validate(request);
        if (!validation.IsValid)
        {
            return ApiProblems.BadRequest(validation.ErrorCode!, validation.ErrorDetail!);
        }

        var job = store.Create(validation.Input!);
        if (!queue.TryEnqueue(job))
        {
            store.Remove(job.JobId);
            return ApiProblems.TooManyRequests(
                "ai_busy",
                "Trop de demandes sont déjà en attente ; réessaie dans un instant.");
        }

        return Results.Accepted(
            $"/api/v1/ai/jobs/{job.JobId}",
            new ChatTurnAcceptedResponse(job.JobId, AiJobStatus.Queued.ToWire()));
    }

    private static IResult ReadJob(string jobId, AiJobStore store, TimeProvider timeProvider)
    {
        store.Prune(timeProvider.GetUtcNow());

        var job = store.Find(jobId);
        if (job is null)
        {
            return ApiProblems.NotFound(
                "job_not_found",
                $"Aucune tâche ne correspond à {jobId}.");
        }

        var snapshot = job.Snapshot();
        return Results.Ok(new AiJobResponse(
            snapshot.JobId,
            snapshot.Status.ToWire(),
            snapshot.Stage?.ToWire(),
            snapshot.Result,
            snapshot.Error));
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
        store.Remove(jobId);
        return Results.NoContent();
    }
}
