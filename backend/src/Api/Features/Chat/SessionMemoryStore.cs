using System.Collections.Concurrent;
using NeighbourhoodExplorer.Api.Features.PreferenceParsing;

namespace NeighbourhoodExplorer.Api.Features.Chat;

public sealed record SessionMemory(
    IReadOnlyList<UnderstoodCriterion> Understood,
    DateTimeOffset UpdatedAt);

public sealed class SessionMemoryStore(TimeProvider timeProvider, AiOptions options)
{
    private readonly ConcurrentDictionary<string, SessionMemory> sessions =
        new(StringComparer.Ordinal);

    public IReadOnlyList<UnderstoodCriterion>? Previous(string sessionId)
    {
        if (!sessions.TryGetValue(sessionId, out var memory))
        {
            return null;
        }

        if (memory.UpdatedAt + options.JobRetention < timeProvider.GetUtcNow())
        {
            sessions.TryRemove(sessionId, out _);
            return null;
        }

        return memory.Understood;
    }

    public void Remember(string sessionId, IReadOnlyList<UnderstoodCriterion> understood)
    {
        sessions[sessionId] = new SessionMemory(understood, timeProvider.GetUtcNow());
    }

    public void Prune(DateTimeOffset now)
    {
        foreach (var entry in sessions)
        {
            if (entry.Value.UpdatedAt + options.JobRetention < now)
            {
                sessions.TryRemove(entry.Key, out _);
            }
        }
    }
}
