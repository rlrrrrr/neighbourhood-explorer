using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using NeighbourhoodExplorer.Api.Features.Chat;
using NeighbourhoodExplorer.Api.Features.PreferenceParsing;

namespace NeighbourhoodExplorer.Api.Tests;

public sealed class ChatEndpointsTests(MetricsApiFixture fixture) : IClassFixture<MetricsApiFixture>
{
    [Fact]
    public async Task Rejects_a_chat_turn_when_the_ai_is_disabled()
    {
        using var client = fixture.Factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/v1/chat/turn",
            Request("Je cherche un quartier calme"));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("ai_disabled", problem.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Rejects_an_invalid_message_before_queueing_a_job()
    {
        using var factory = CreateAiFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/v1/chat/turn",
            Request("a"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("invalid_text", problem.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Ranks_neighborhoods_from_a_natural_language_message()
    {
        using var factory = CreateAiFactory();
        using var client = factory.CreateClient();

        var result = await RunTurnAsync(client, Request("Je cherche un quartier calme"));

        Assert.Equal(PreferenceThresholds.MethodVersion, result.MethodVersion);
        Assert.NotEmpty(result.Message);
        Assert.NotEmpty(result.Matches);
        Assert.Equal(
            long.Parse(fixture.ModaNeighborhoodId),
            result.Matches[0].NeighborhoodId);
        Assert.Equal("Moda Mahallesi", result.Matches[0].Name);
        Assert.Equal("positive", result.Matches[0].Reasons[0].Effect);
        Assert.Contains("calm", result.Coverage.Approximated);
        Assert.Equal("population_density", result.Matches[0].Reasons[0].MetricKey);
        Assert.Contains(result.Actions, action => action.Type == "showMatches");
    }

    [Fact]
    public async Task Opens_the_map_when_the_message_is_only_a_neighborhood_name()
    {
        using var factory = CreateAiFactory();
        using var client = factory.CreateClient();

        var result = await RunTurnAsync(client, Request("Moda Mahallesi"));

        Assert.Empty(result.Matches);
        var action = Assert.Single(result.Actions);
        Assert.Equal("openCard", action.Type);
        Assert.Equal(
            long.Parse(fixture.ModaNeighborhoodId),
            Assert.Single(action.Options).Id);
    }

    [Fact]
    public async Task Frames_a_district_when_the_message_is_only_a_district_name()
    {
        using var factory = CreateAiFactory();
        using var client = factory.CreateClient();

        var result = await RunTurnAsync(client, Request("Kadıköy"));

        var action = Assert.Single(result.Actions);
        Assert.Equal("fitBounds", action.Type);
        Assert.Equal("district", Assert.Single(action.Options).Level);
    }

    [Fact]
    public async Task Uses_a_district_weighted_mean_when_the_reference_is_a_district()
    {
        using var factory = CreateAiFactory();
        using var client = factory.CreateClient();

        var result = await RunTurnAsync(client, Request("Un quartier comme Kadıköy"));

        Assert.NotNull(result.Reference);
        Assert.Equal("Kadıköy", result.Reference.Name);
        Assert.Equal("district", result.Reference.Level);
        Assert.Equal("district_weighted_mean", result.Reference.Profile);
        Assert.Empty(result.Matches);
    }

    [Fact]
    public async Task Reports_an_unsupported_price_topic_without_using_it()
    {
        using var factory = CreateAiFactory();
        using var client = factory.CreateClient();

        var result = await RunTurnAsync(
            client,
            Request("Je cherche un quartier calme mais pas cher"));

        Assert.Equal("price", Assert.Single(result.Coverage.NotCovered).Topic);
        Assert.Contains(
            result.Actions,
            action => action.Type == "ask" && action.Code == "unsupported_price");
    }

    [Fact]
    public async Task Runs_a_predefined_suggestion_without_calling_the_model()
    {
        using var client = fixture.Factory.CreateClient();

        var result = await RunTurnAsync(
            client,
            Request("Un quartier calme", suggestionKey: "calm"));

        Assert.Equal(PreferenceThresholds.MethodVersion, result.MethodVersion);
        Assert.Contains("calm", result.Coverage.Approximated);
        Assert.NotEmpty(result.Matches);
        Assert.Contains(result.Actions, action => action.Type == "showMatches");
    }

    [Fact]
    public async Task Rejects_an_unknown_suggestion_key()
    {
        using var client = fixture.Factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/v1/chat/turn",
            Request("Un quartier calme", suggestionKey: "nightclub"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("invalid_suggestion", problem.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Returns_the_same_job_for_the_same_client_request_id()
    {
        using var factory = CreateAiFactory();
        using var client = factory.CreateClient();
        var request = Request("Je cherche un quartier calme") with
        {
            ClientRequestId = $"turn-{Guid.NewGuid():N}",
        };

        using var first = await client.PostAsJsonAsync("/api/v1/chat/turn", request);
        Assert.Equal(HttpStatusCode.Accepted, first.StatusCode);
        var accepted = await first.Content.ReadFromJsonAsync<ChatTurnAcceptedResponse>();

        using var second = await client.PostAsJsonAsync("/api/v1/chat/turn", request);
        Assert.Equal(HttpStatusCode.Accepted, second.StatusCode);
        var repeated = await second.Content.ReadFromJsonAsync<ChatTurnAcceptedResponse>();

        Assert.Equal(accepted!.JobId, repeated!.JobId);
    }

    [Fact]
    public async Task Repeats_a_finished_turn_with_200_instead_of_starting_a_second_job()
    {
        using var factory = CreateAiFactory();
        using var client = factory.CreateClient();
        var request = Request("Je cherche un quartier calme") with
        {
            ClientRequestId = $"turn-{Guid.NewGuid():N}",
        };

        await RunTurnAsync(client, request);

        using var repeated = await client.PostAsJsonAsync("/api/v1/chat/turn", request);
        Assert.Equal(HttpStatusCode.OK, repeated.StatusCode);
        var job = await repeated.Content.ReadFromJsonAsync<AiJobResponse>();
        Assert.NotNull(job);
        Assert.Equal("done", job.Status);
        Assert.NotNull(job.Result);
    }

    [Fact]
    public async Task Returns_not_found_for_an_unknown_job()
    {
        using var client = fixture.Factory.CreateClient();

        using var response = await client.GetAsync("/api/v1/ai/jobs/unknown");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private WebApplicationFactory<Program> CreateAiFactory() =>
        fixture.Factory.WithWebHostBuilder(builder => builder
            .UseSetting("AI_ENABLED", "true")
            .UseSetting("AI_PROVIDER", "fake"));

    private static ChatTurnRequest Request(
        string text,
        string? suggestionKey = null) =>
        new(
            Guid.NewGuid().ToString("D"),
            text,
            "fr",
            new ChatMapContext { CityId = 34 },
            null,
            suggestionKey);

    private static async Task<ChatTurnResult> RunTurnAsync(
        HttpClient client,
        ChatTurnRequest request)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/chat/turn", request);
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

        var accepted = await response.Content.ReadFromJsonAsync<ChatTurnAcceptedResponse>();
        Assert.NotNull(accepted);
        Assert.Contains(accepted.Status, new[] { "queued", "running" });

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        while (!timeout.IsCancellationRequested)
        {
            using var jobResponse = await client.GetAsync($"/api/v1/ai/jobs/{accepted.JobId}");
            Assert.Equal(HttpStatusCode.OK, jobResponse.StatusCode);

            var job = await jobResponse.Content.ReadFromJsonAsync<AiJobResponse>();
            Assert.NotNull(job);

            if (job.Status == "failed")
            {
                Assert.Fail($"Le job a échoué : {job.Error?.Code} — {job.Error?.Detail}");
            }

            if (job.Status == "done")
            {
                Assert.NotNull(job.Result);
                return job.Result;
            }

            try
            {
                await Task.Delay(25, timeout.Token);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        throw new TimeoutException($"Le job {accepted.JobId} n'a pas terminé à temps.");
    }
}
