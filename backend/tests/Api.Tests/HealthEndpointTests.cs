using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using NeighbourhoodExplorer.Api;

namespace NeighbourhoodExplorer.Api.Tests;

public class HealthEndpointTests
{
    [Fact]
    public async Task Health_reports_disabled_ai_and_missing_database_when_not_configured()
    {
        using var factory = CreateFactory(aiEnabled: "false");
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/v1/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var health = await response.Content.ReadFromJsonAsync<HealthResponse>();
        Assert.NotNull(health);
        Assert.Equal("unavailable", health.Database);
        Assert.Equal("disabled", health.Ai);
        Assert.Null(health.DataVersion);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal(
            "strict-origin-when-cross-origin",
            response.Headers.GetValues("Referrer-Policy").Single());
    }

    [Fact]
    public void Rejects_an_invalid_forwarded_proxy_address()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseSetting("AI_ENABLED", "false")
            .UseSetting("DATABASE_CONNECTION_STRING", "")
            .UseSetting("FORWARDED_HEADERS_KNOWN_PROXIES", "not-an-ip"));

        Assert.Throws<InvalidOperationException>(() => factory.CreateClient());
    }

    [Fact]
    public async Task Health_reports_ready_ai_when_the_deterministic_fake_model_is_enabled()
    {
        using var factory = CreateFactory(aiEnabled: "true");
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/v1/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var health = await response.Content.ReadFromJsonAsync<HealthResponse>();
        Assert.NotNull(health);
        Assert.Equal("ready", health.Ai);
    }

    private static WebApplicationFactory<Program> CreateFactory(string aiEnabled) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseSetting("AI_ENABLED", aiEnabled)
            .UseSetting("AI_PROVIDER", "fake")
            .UseSetting("AI_ENDPOINT", "")
            .UseSetting("DATABASE_CONNECTION_STRING", ""));
}
