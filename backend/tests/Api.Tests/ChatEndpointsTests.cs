using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using NeighbourhoodExplorer.Api.Features.Chat;
using NeighbourhoodExplorer.Api.Features.Judgments;

namespace NeighbourhoodExplorer.Api.Tests;

public sealed class ChatEndpointsTests(MetricsApiFixture fixture) : IClassFixture<MetricsApiFixture>
{
    [Fact]
    public async Task Rejects_a_chat_turn_when_the_ai_is_disabled()
    {
        using var client = fixture.Factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/v1/chat/turn",
            new ChatTurnRequest(34, "Je cherche un quartier calme", "fr"));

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
            new ChatTurnRequest(34, "a", "fr"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("invalid_text", problem.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Ranks_neighborhoods_from_a_natural_language_message()
    {
        using var factory = CreateAiFactory();
        using var client = factory.CreateClient();

        var result = await RunTurnAsync(
            client,
            new ChatTurnRequest(34, "Je cherche un quartier calme", "fr"));

        Assert.Equal(JudgmentThresholds.MethodVersion, result.MethodVersion);
        Assert.NotEmpty(result.Matches);
        Assert.Equal(
            long.Parse(fixture.ModaNeighborhoodId),
            result.Matches[0].NeighborhoodId);
        Assert.Equal("Moda Mahallesi", result.Matches[0].Name);
        Assert.Equal("positive", result.Matches[0].Reasons[0].Effect);
        Assert.Contains("calm", result.Coverage.Approximated);
        Assert.Equal("population_density", result.Matches[0].Reasons[0].MetricKey);
    }

    [Fact]
    public async Task Opens_the_map_when_the_message_is_only_a_neighborhood_name()
    {
        using var factory = CreateAiFactory();
        using var client = factory.CreateClient();

        var result = await RunTurnAsync(
            client,
            new ChatTurnRequest(34, "Moda Mahallesi", "fr"));

        Assert.Empty(result.Matches);
        var action = Assert.Single(result.Actions);
        Assert.Equal("open", action.Type);
        Assert.Equal(
            long.Parse(fixture.ModaNeighborhoodId),
            Assert.Single(action.Options).Id);
    }

    [Fact]
    public async Task Asks_for_a_neighborhood_when_the_reference_is_a_district()
    {
        using var factory = CreateAiFactory();
        using var client = factory.CreateClient();

        var result = await RunTurnAsync(
            client,
            new ChatTurnRequest(34, "Un quartier comme Kadıköy", "fr"));

        var action = Assert.Single(result.Actions);
        Assert.Equal("ask", action.Type);
        Assert.Equal("reference_is_district", action.Code);
        Assert.Equal(2, action.Options.Count);
    }

    [Fact]
    public async Task Reports_an_unsupported_price_topic_without_using_it()
    {
        using var factory = CreateAiFactory();
        using var client = factory.CreateClient();

        var result = await RunTurnAsync(
            client,
            new ChatTurnRequest(34, "Je cherche un quartier calme mais pas cher", "fr"));

        Assert.Contains("price", result.Coverage.NotCovered);
        Assert.Contains(
            result.Actions,
            action => action.Type == "notice" && action.Code == "unsupported_price");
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

    private static async Task<ChatTurnResult> RunTurnAsync(
        HttpClient client,
        ChatTurnRequest request)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/chat/turn", request);
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

        var accepted = await response.Content.ReadFromJsonAsync<ChatTurnAcceptedResponse>();
        Assert.NotNull(accepted);
        Assert.Equal("queued", accepted.Status);

        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (DateTime.UtcNow < deadline)
        {
            using var jobResponse = await client.GetAsync($"/api/v1/ai/jobs/{accepted.JobId}");
            Assert.Equal(HttpStatusCode.OK, jobResponse.StatusCode);

            var job = await jobResponse.Content.ReadFromJsonAsync<AiJobResponse>();
            Assert.NotNull(job);

            if (job.Status == "failed")
            {
                Assert.Fail($"Le job a échoué : {job.Error?.Code} — {job.Error?.Detail}");
            }

            if (job.Status == "succeeded")
            {
                Assert.NotNull(job.Result);
                return job.Result;
            }

            await Task.Delay(25);
        }

        throw new TimeoutException($"Le job {accepted.JobId} n'a pas terminé à temps.");
    }
}
