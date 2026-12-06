using System.Net;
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
    private static readonly TimeSpan ProbeInterval = TimeSpan.FromSeconds(30);

    private static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Enabled || !options.UsesRemoteModel)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            await ProbeAsync(stoppingToken);

            try
            {
                await Task.Delay(ProbeInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private async Task ProbeAsync(CancellationToken stoppingToken)
    {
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
            timeout.CancelAfter(ProbeTimeout);
            using var client = httpClientFactory.CreateClient("clef");
            using var response = await client.SendAsync(request, timeout.Token);
            if (response.IsSuccessStatusCode)
            {
                availability.MarkReady();
                return;
            }

            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                availability.MarkUnauthorized();
                logger.LogWarning(
                    "AI warmup probe rejected the credentials with HTTP {StatusCode}",
                    (int)response.StatusCode);
                return;
            }

            logger.LogWarning(
                "AI warmup probe returned HTTP {StatusCode}",
                (int)response.StatusCode);
        }
        catch (Exception exception) when (
            !stoppingToken.IsCancellationRequested
            && exception is HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning(exception, "AI warmup probe failed");
        }

        availability.MarkUnavailable();
    }
}
