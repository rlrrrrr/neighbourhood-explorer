using NeighbourhoodExplorer.Api.Features.Chat;
using NeighbourhoodExplorer.Api.Features.PreferenceParsing;

namespace NeighbourhoodExplorer.Api.Tests;

public class AiJobStoreTests
{
    private static readonly ChatTurnInput Input = new(
        "3f2504e0-4f89-11d3-9a0c-0305e82c3301",
        "un quartier calme",
        "fr",
        34,
        null,
        null);

    [Fact]
    public void Prune_removes_a_finished_job_after_the_retention_window()
    {
        var time = new MutableTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var store = new AiJobStore(time, CreateOptions(TimeSpan.FromSeconds(10)));
        Assert.True(store.TryCreate(Input, out var job, out _));
        job!.Succeed(EmptyResult());

        time.Advance(TimeSpan.FromSeconds(11));
        store.Prune(time.GetUtcNow());

        Assert.Null(store.Find(job.JobId));
    }

    [Fact]
    public void Prune_keeps_a_finished_job_inside_the_retention_window()
    {
        var time = new MutableTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var store = new AiJobStore(time, CreateOptions(TimeSpan.FromSeconds(10)));
        Assert.True(store.TryCreate(Input, out var job, out _));
        job!.Succeed(EmptyResult());

        time.Advance(TimeSpan.FromSeconds(9));
        store.Prune(time.GetUtcNow());

        Assert.NotNull(store.Find(job.JobId));
    }

    [Fact]
    public void Refuses_a_second_job_while_one_is_active_and_returns_its_id()
    {
        var time = new MutableTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var store = new AiJobStore(time, CreateOptions(TimeSpan.FromMinutes(30)));
        Assert.True(store.TryCreate(Input, out var first, out _));

        var created = store.TryCreate(Input, out var second, out var activeJobId);

        Assert.False(created);
        Assert.Null(second);
        Assert.Equal(first!.JobId, activeJobId);
    }

    [Fact]
    public void Accepts_a_new_job_once_the_previous_one_is_finished()
    {
        var time = new MutableTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var store = new AiJobStore(time, CreateOptions(TimeSpan.FromMinutes(30)));
        Assert.True(store.TryCreate(Input, out var first, out _));
        first!.Succeed(EmptyResult());

        Assert.True(store.TryCreate(Input, out var second, out _));
        Assert.NotEqual(first.JobId, second!.JobId);
    }

    [Fact]
    public void Finds_a_job_by_its_client_request_id()
    {
        var time = new MutableTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var store = new AiJobStore(time, CreateOptions(TimeSpan.FromMinutes(30)));
        Assert.True(store.TryCreate(Input with { ClientRequestId = "turn-42" }, out var job, out _));

        Assert.Equal(job!.JobId, store.FindByClientRequestId("turn-42")?.JobId);
    }

    private static ChatTurnResult EmptyResult() =>
        new(
            "",
            [],
            [],
            null,
            new ChatCoverage([], [], [], []),
            PreferenceThresholds.MethodVersion);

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
