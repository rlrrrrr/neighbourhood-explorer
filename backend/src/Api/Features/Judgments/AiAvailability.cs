namespace NeighbourhoodExplorer.Api.Features.Judgments;

public sealed class AiAvailability(AiOptions options)
{
    private string status = !options.Enabled
        ? "disabled"
        : options.UsesRemoteModel
            ? "warming"
            : "ready";

    public string Status => status;

    public void MarkReady()
    {
        if (options.Enabled)
        {
            status = "ready";
        }
    }

    public void MarkUnavailable()
    {
        status = options.Enabled ? "unavailable" : "disabled";
    }
}
