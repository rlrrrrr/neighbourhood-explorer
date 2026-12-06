using NeighbourhoodExplorer.Api.Features.PreferenceParsing;

namespace NeighbourhoodExplorer.Api.Features.Chat;

public sealed class AiJobWorker(
    AiJobQueue queue,
    AiJobStore store,
    SessionMemoryStore sessions,
    ChatTurnPipeline pipeline,
    AiOptions options,
    TimeProvider timeProvider,
    ILogger<AiJobWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var job in queue.Reader.ReadAllAsync(stoppingToken))
        {
            store.Prune(timeProvider.GetUtcNow());
            sessions.Prune(timeProvider.GetUtcNow());

            if (job.IsTerminal)
            {
                continue;
            }

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
            timeout.CancelAfter(options.JobTimeout);
            job.AttachCancellation(timeout);
            job.ReportStage(ChatStage.Gates);

            using var scope = logger.BeginScope(new Dictionary<string, object?>
            {
                ["jobId"] = job.JobId,
                ["methodVersion"] = PreferenceThresholds.MethodVersion,
            });

            try
            {
                var outcome = await pipeline.RunAsync(job.Input, job.ReportStage, timeout.Token);
                job.Succeed(outcome.Result);
                sessions.Remember(job.Input.SessionId, outcome.Understood);
            }
            catch (OperationCanceledException)
            {
                if (job.Snapshot().Status == AiJobStatus.Cancelled)
                {
                    continue;
                }

                if (stoppingToken.IsCancellationRequested)
                {
                    job.MarkCancelled();
                }
                else
                {
                    job.Fail("ai_timeout", "Le calcul a dépassé le temps imparti.");
                }
            }
            catch (ChatPipelineException exception)
            {
                job.Fail(exception.Code, exception.Message);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Chat job failed with an unexpected error");
                job.Fail("internal", "Une erreur interne est survenue.");
            }
            finally
            {
                job.DetachCancellation();
            }
        }
    }
}
