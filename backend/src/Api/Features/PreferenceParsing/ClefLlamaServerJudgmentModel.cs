using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace NeighbourhoodExplorer.Api.Features.PreferenceParsing;

public sealed class ClefLlamaServerJudgmentModel(HttpClient httpClient, AiOptions options) : IJudgmentModel
{
    public async Task<IReadOnlyDictionary<string, JudgmentAnswer>> JudgeAsync(
        JudgmentRequest request,
        CancellationToken cancellationToken)
    {
        var payload = new JsonObject
        {
            ["model"] = options.Model,
            ["state"] = JudgmentPayload.BuildState(request.State),
            ["questions"] = JudgmentPayload.BuildQuestions(request.Questions),
        };

        try
        {
            using var message = new HttpRequestMessage(HttpMethod.Post, "v1/systemone")
            {
                Content = new StringContent(
                    payload.ToJsonString(),
                    Encoding.UTF8,
                    "application/json"),
            };

            if (options.Username.Length > 0)
            {
                var credentials = Convert.ToBase64String(
                    Encoding.UTF8.GetBytes($"{options.Username}:{options.Password}"));
                message.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);
            }

            using var response = await httpClient.SendAsync(message, cancellationToken);

            if ((int)response.StatusCode == StatusCodes.Status429TooManyRequests)
            {
                throw new JudgmentModelException("ai_busy", "Le modèle traite déjà une requête.");
            }

            if (response.StatusCode is System.Net.HttpStatusCode.Unauthorized
                or System.Net.HttpStatusCode.Forbidden)
            {
                throw new JudgmentModelException(
                    "ai_unauthorized",
                    "Le modèle a refusé les identifiants.");
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new JudgmentModelException(
                    "ai_unavailable",
                    $"Le modèle a répondu HTTP {(int)response.StatusCode}.");
            }

            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            using var document = JsonDocument.Parse(body);
            return JudgmentAnswerParser.Parse(document.RootElement);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new JudgmentModelException(
                "ai_timeout",
                "Le modèle n'a pas répondu dans le délai imparti.");
        }
        catch (HttpRequestException exception)
        {
            throw new JudgmentModelException(
                "ai_unavailable",
                $"Le modèle est injoignable ({exception.HttpRequestError}).");
        }
        catch (JsonException)
        {
            throw new JudgmentModelException(
                "invalid_response",
                "La réponse du modèle n'est pas un JSON valide.");
        }
    }

    public static void ConfigureHttpClient(HttpClient httpClient, AiOptions options)
    {
        httpClient.BaseAddress = new Uri(options.Endpoint + "/", UriKind.Absolute);
        httpClient.Timeout = options.RequestTimeout;
        httpClient.DefaultRequestHeaders.Accept.Add(
            new MediaTypeWithQualityHeaderValue("application/json"));
    }
}
