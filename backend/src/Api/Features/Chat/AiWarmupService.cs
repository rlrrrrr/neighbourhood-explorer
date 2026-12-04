using System.Net.Http.Headers;
using System.Text;
using NeighbourhoodExplorer.Api.Features.PreferenceParsing;

namespace NeighbourhoodExplorer.Api.Features.Chat;

public sealed class AiWarmupService(
    AiOptions options,
    AiAvailability availability,
    IHttpClientFactory httpClientFactory,
    ILogger<AiWarmupService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Enabled || !options.UsesRemoteModel)
        {
            return;
        }

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "health");
            if (options.Username.Length > 0)
            {
                var credentials = Convert.ToBase64String(
                    Encoding.UTF8.GetBytes($"{options.Username}:{options.Password}"));
                request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);
            }

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(15));
            using var client = httpClientFactory.CreateClient("clef");
            using var response = await client.SendAsync(request, timeout.Token);
            if (response.IsSuccessStatusCode)
            {
                availability.MarkReady();
                return;
            }

            logger.LogWarning(
                "AI warmup probe returned HTTP {StatusCode}",
                (int)response.StatusCode);
        }
        catch (Exception exception) when (
            exception is HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning(exception, "AI warmup probe failed");
        }

        availability.MarkUnavailable();
    }
}
