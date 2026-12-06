namespace NeighbourhoodExplorer.Api.Features.PreferenceParsing;

public sealed class AiAvailability(AiOptions options)
{
    private string status = !options.Enabled
        ? "disabled"
        : options.UsesRemoteModel
            ? "warming"
            : "ready";

    public string Status => Volatile.Read(ref status);

    public bool IsBlocked => Status is "unavailable" or "unauthorized";

    public void MarkReady()
    {
        if (options.Enabled)
        {
            Volatile.Write(ref status, "ready");
        }
    }

    public void MarkUnauthorized()
    {
        if (options.Enabled)
        {
            Volatile.Write(ref status, "unauthorized");
        }
    }

    public void MarkUnavailable()
    {
        Volatile.Write(ref status, options.Enabled ? "unavailable" : "disabled");
    }
}
