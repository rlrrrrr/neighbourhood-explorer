using NeighbourhoodExplorer.Api.Features.PreferenceParsing;

namespace NeighbourhoodExplorer.Api.Tests;

public sealed class AiOptionsTests
{
    [Fact]
    public void Rejects_credentials_sent_over_plain_http_to_a_remote_host()
    {
        var options = Options(endpoint: "http://clef.example.com", username: "person", password: "secret");

        var exception = Assert.Throws<InvalidOperationException>(options.Validate);

        Assert.Contains("https://", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("http://localhost:8080")]
    [InlineData("http://127.0.0.1:8080")]
    [InlineData("https://clef.example.com")]
    public void Accepts_credentials_over_https_or_loopback(string endpoint)
    {
        var options = Options(endpoint: endpoint, username: "person", password: "secret");

        options.Validate();
    }

    [Fact]
    public void Accepts_plain_http_without_credentials()
    {
        var options = Options(endpoint: "http://clef.example.com", username: "", password: "");

        options.Validate();
    }

    private static AiOptions Options(string endpoint, string username, string password) =>
        new(
            Enabled: true,
            Provider: AiOptions.ClefProvider,
            Endpoint: endpoint,
            Username: username,
            Password: password,
            Model: "clef-flash",
            RequestTimeout: TimeSpan.FromSeconds(120),
            JobTimeout: TimeSpan.FromSeconds(180),
            QueueCapacity: 3,
            JobRetention: TimeSpan.FromMinutes(30));
}
