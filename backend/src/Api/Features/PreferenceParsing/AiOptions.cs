namespace NeighbourhoodExplorer.Api.Features.PreferenceParsing;

public sealed record AiOptions(
    bool Enabled,
    string Provider,
    string Endpoint,
    string Username,
    string Password,
    string Model,
    TimeSpan RequestTimeout,
    TimeSpan JobTimeout,
    int QueueCapacity,
    TimeSpan JobRetention)
{
    public const string FakeProvider = "fake";

    public const string ClefProvider = "clef-server";

    public static AiOptions FromConfiguration(IConfiguration configuration)
    {
        var endpoint = (configuration["AI_ENDPOINT"] ?? "").Trim().TrimEnd('/');
        if (endpoint.EndsWith("/v1/systemone", StringComparison.OrdinalIgnoreCase))
        {
            endpoint = endpoint[..^"/v1/systemone".Length];
        }

        var model = configuration["AI_MODEL"];

        return new AiOptions(
            Enabled: string.Equals(configuration["AI_ENABLED"], "true", StringComparison.OrdinalIgnoreCase),
            Provider: (configuration["AI_PROVIDER"] ?? FakeProvider).Trim().ToLowerInvariant(),
            Endpoint: endpoint,
            Username: configuration["AI_USERNAME"] ?? "",
            Password: configuration["AI_PASSWORD"] ?? "",
            Model: string.IsNullOrWhiteSpace(model) ? "clef-flash" : model,
            RequestTimeout: TimeSpan.FromSeconds(
                ReadPositiveInt(configuration, "AI_REQUEST_TIMEOUT_SECONDS", 120)),
            JobTimeout: TimeSpan.FromSeconds(ReadPositiveInt(configuration, "AI_JOB_TIMEOUT_SECONDS", 180)),
            QueueCapacity: ReadPositiveInt(configuration, "AI_QUEUE_CAPACITY", 3),
            JobRetention: TimeSpan.FromSeconds(
                ReadPositiveInt(configuration, "AI_JOB_RETENTION_SECONDS", 1800)));
    }

    public bool UsesRemoteModel => string.Equals(Provider, ClefProvider, StringComparison.Ordinal);

    public void Validate()
    {
        if (!Enabled)
        {
            return;
        }

        if (!UsesRemoteModel && !string.Equals(Provider, FakeProvider, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"AI_PROVIDER « {Provider} » inconnu : utiliser « {FakeProvider} » ou « {ClefProvider} ».");
        }

        if (UsesRemoteModel && Endpoint.Length == 0)
        {
            throw new InvalidOperationException(
                "AI_ENABLED=true avec AI_PROVIDER=clef-server exige AI_ENDPOINT (URL de base du serveur CLEF).");
        }

        if (UsesRemoteModel && Username.Length > 0 && SendsCredentialsOverPlainHttp())
        {
            throw new InvalidOperationException(
                "AI_USERNAME/AI_PASSWORD ne peuvent être envoyés que vers une URL https:// "
                + "(exception : localhost en développement).");
        }
    }

    private bool SendsCredentialsOverPlainHttp()
    {
        if (!Uri.TryCreate(Endpoint, UriKind.Absolute, out var endpoint))
        {
            return false;
        }

        if (endpoint.Scheme != Uri.UriSchemeHttp)
        {
            return false;
        }

        return !(endpoint.IsLoopback
            || string.Equals(endpoint.Host, "localhost", StringComparison.OrdinalIgnoreCase));
    }

    private static int ReadPositiveInt(IConfiguration configuration, string key, int fallback) =>
        int.TryParse(configuration[key], out var value) && value > 0 ? value : fallback;
}
