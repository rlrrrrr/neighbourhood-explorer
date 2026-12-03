using NeighbourhoodExplorer.Api.Features.Judgments;

namespace NeighbourhoodExplorer.Api.Features.Chat;

public sealed class AiJobWorker(
    AiJobQueue queue,
    AiJobStore store,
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
                ["methodVersion"] = JudgmentThresholds.MethodVersion,
            });

            try
            {
                var result = await pipeline.RunAsync(job.Input, job.ReportStage, timeout.Token);
                job.Succeed(result);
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
                job.Fail("internal_error", "Une erreur interne est survenue.");
            }
            finally
            {
                job.DetachCancellation();
            }
        }
    }
}
