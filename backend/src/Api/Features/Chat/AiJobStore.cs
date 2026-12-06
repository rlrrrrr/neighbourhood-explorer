using System.Collections.Concurrent;
using NeighbourhoodExplorer.Api.Features.PreferenceParsing;

namespace NeighbourhoodExplorer.Api.Features.Chat;

public enum AiJobStatus
{
    Queued,
    Running,
    Done,
    Failed,
    Cancelled,
}

public static class AiJobStatusNames
{
    public static string ToWire(this AiJobStatus status) => status switch
    {
        AiJobStatus.Queued => "queued",
        AiJobStatus.Running => "running",
        AiJobStatus.Done => "done",
        AiJobStatus.Failed => "failed",
        AiJobStatus.Cancelled => "cancelled",
        _ => "unknown",
    };
}

public sealed record AiJobSnapshot(
    string JobId,
    AiJobStatus Status,
    ChatStage? Stage,
    ChatTurnResult? Result,
    AiJobErrorResponse? Error,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed class AiJob(
    string jobId,
    ChatTurnInput input,
    TimeProvider timeProvider)
{
    private readonly object sync = new();
    private AiJobStatus status = AiJobStatus.Queued;
    private ChatStage? stage;
    private ChatTurnResult? result;
    private AiJobErrorResponse? error;
    private DateTimeOffset updatedAt = timeProvider.GetUtcNow();
    private CancellationTokenSource? cancellation;

    public string JobId { get; } = jobId;

    public ChatTurnInput Input { get; } = input;

    public string? ClientRequestId => Input.ClientRequestId;

    public AiJobSnapshot Snapshot()
    {
        lock (sync)
        {
            return new AiJobSnapshot(
                JobId,
                status,
                stage,
                result,
                error,
                CreatedAt,
                updatedAt);
        }
    }

    public DateTimeOffset CreatedAt { get; } = timeProvider.GetUtcNow();

    public bool IsTerminal
    {
        get
        {
            lock (sync)
            {
                return IsTerminalStatus(status);
            }
        }
    }

    public void AttachCancellation(CancellationTokenSource source)
    {
        lock (sync)
        {
            cancellation = source;
        }
    }

    public void DetachCancellation()
    {
        lock (sync)
        {
            cancellation = null;
        }
    }

    public void ReportStage(ChatStage value)
    {
        lock (sync)
        {
            if (IsTerminalStatus(status))
            {
                return;
            }

            status = AiJobStatus.Running;
            stage = value;
            updatedAt = timeProvider.GetUtcNow();
        }
    }

    public void Succeed(ChatTurnResult value)
    {
        lock (sync)
        {
            if (IsTerminalStatus(status))
            {
                return;
            }

            status = AiJobStatus.Done;
            result = value;
            stage = null;
            updatedAt = timeProvider.GetUtcNow();
        }
    }

    public void Fail(string code, string detail)
    {
        lock (sync)
        {
            if (IsTerminalStatus(status))
            {
                return;
            }

            status = AiJobStatus.Failed;
            error = new AiJobErrorResponse(code, detail);
            stage = null;
            updatedAt = timeProvider.GetUtcNow();
        }
    }

    public void MarkCancelled()
    {
        lock (sync)
        {
            if (IsTerminalStatus(status))
            {
                return;
            }

            status = AiJobStatus.Cancelled;
            stage = null;
            updatedAt = timeProvider.GetUtcNow();
            cancellation?.Cancel();
        }
    }

    private static bool IsTerminalStatus(AiJobStatus value) =>
        value is AiJobStatus.Done or AiJobStatus.Failed or AiJobStatus.Cancelled;
}

public sealed class AiJobStore(TimeProvider timeProvider, AiOptions options)
{
    private readonly ConcurrentDictionary<string, AiJob> jobs =
        new(StringComparer.Ordinal);

    private readonly object sync = new();

    private string? activeJobId;

    public bool TryCreate(ChatTurnInput input, out AiJob? job, out string? activeJobId)
    {
        lock (sync)
        {
            if (this.activeJobId is { } current)
            {
                if (jobs.TryGetValue(current, out var active) && !active.IsTerminal)
                {
                    job = null;
                    activeJobId = current;
                    return false;
                }

                this.activeJobId = null;
            }

            var created = new AiJob(Guid.NewGuid().ToString("N"), input, timeProvider);
            jobs[created.JobId] = created;
            this.activeJobId = created.JobId;
            job = created;
            activeJobId = null;
            return true;
        }
    }

    public AiJob? Find(string jobId) =>
        jobs.TryGetValue(jobId, out var job) ? job : null;

    public AiJob? FindByClientRequestId(string clientRequestId) =>
        jobs.Values.FirstOrDefault(job => job.ClientRequestId == clientRequestId);

    public bool Remove(string jobId)
    {
        lock (sync)
        {
            if (activeJobId == jobId)
            {
                activeJobId = null;
            }

            return jobs.TryRemove(jobId, out _);
        }
    }

    public int QueuePosition(AiJob job)
    {
        var position = 0;
        foreach (var candidate in jobs.Values)
        {
            if (candidate.JobId == job.JobId)
            {
                return position;
            }

            var snapshot = candidate.Snapshot();
            if (snapshot.Status == AiJobStatus.Queued
                && snapshot.CreatedAt <= job.CreatedAt)
            {
                position++;
            }
        }

        return 0;
    }

    public void Prune(DateTimeOffset now)
    {
        foreach (var entry in jobs)
        {
            var snapshot = entry.Value.Snapshot();
            if (snapshot.Status is AiJobStatus.Done or AiJobStatus.Failed or AiJobStatus.Cancelled
                && snapshot.UpdatedAt + options.JobRetention < now)
            {
                Remove(entry.Key);
            }
        }
    }
}

public sealed class AiJobQueue
{
    private readonly System.Threading.Channels.Channel<AiJob> channel;

    public AiJobQueue(AiOptions options)
    {
        channel = System.Threading.Channels.Channel.CreateBounded<AiJob>(
            new System.Threading.Channels.BoundedChannelOptions(options.QueueCapacity)
            {
                FullMode = System.Threading.Channels.BoundedChannelFullMode.Wait,
                SingleReader = true,
                SingleWriter = false,
            });
    }

    public System.Threading.Channels.ChannelReader<AiJob> Reader => channel.Reader;

    public bool TryEnqueue(AiJob job) => channel.Writer.TryWrite(job);
}
