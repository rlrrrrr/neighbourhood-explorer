using NeighbourhoodExplorer.Api.Features.Chat;
using NeighbourhoodExplorer.Api.Features.Judgments;

namespace NeighbourhoodExplorer.Api.Tests;

public class AiJobStoreTests
{
    [Fact]
    public void Prune_removes_a_finished_job_after_the_retention_window()
    {
        var time = new MutableTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var store = new AiJobStore(time, CreateOptions(TimeSpan.FromSeconds(10)));
        var job = store.Create(new ChatTurnInput(34, "un quartier calme", "fr"));
        job.Succeed(new ChatTurnResult(
            [],
            null,
            new ChatCoverage([], [], [], []),
            [],
            JudgmentThresholds.MethodVersion));

        time.Advance(TimeSpan.FromSeconds(11));
        store.Prune(time.GetUtcNow());

        Assert.Null(store.Find(job.JobId));
    }

    [Fact]
    public void Prune_keeps_a_finished_job_inside_the_retention_window()
    {
        var time = new MutableTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var store = new AiJobStore(time, CreateOptions(TimeSpan.FromSeconds(10)));
        var job = store.Create(new ChatTurnInput(34, "un quartier calme", "fr"));
        job.Succeed(new ChatTurnResult(
            [],
            null,
            new ChatCoverage([], [], [], []),
            [],
            JudgmentThresholds.MethodVersion));

        time.Advance(TimeSpan.FromSeconds(9));
        store.Prune(time.GetUtcNow());

        Assert.NotNull(store.Find(job.JobId));
    }

    private static AiOptions CreateOptions(TimeSpan retention) =>
        new(
            Enabled: true,
            Provider: AiOptions.FakeProvider,
            Endpoint: "",
            Username: "",
            Password: "",
            Model: "clef-flash",
            RequestTimeout: TimeSpan.FromSeconds(1),
            JobTimeout: TimeSpan.FromSeconds(2),
            QueueCapacity: 3,
            JobRetention: retention);

    private sealed class MutableTimeProvider(DateTimeOffset start) : TimeProvider
    {
        private DateTimeOffset now = start;

        public override DateTimeOffset GetUtcNow() => now;

        public void Advance(TimeSpan duration) => now += duration;
    }
}
