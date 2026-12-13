using System.Collections.Concurrent;

namespace DevHangar.Core.Stats;

public sealed class StatsSubscriptions : IStatsSubscriptions
{
    private readonly ConcurrentDictionary<string, HashSet<Guid>> _byConnection = new();

    public void Subscribe(string connectionId, Guid workspaceId)
    {
        var set = _byConnection.GetOrAdd(connectionId, _ => []);

        lock (set)
        {
            set.Add(workspaceId);
        }
    }

    public void Unsubscribe(string connectionId, Guid workspaceId)
    {
        if (!_byConnection.TryGetValue(connectionId, out var set))
        {
            return;
        }

        lock (set)
        {
            set.Remove(workspaceId);
        }
    }

    public void RemoveConnection(string connectionId)
    {
        _byConnection.TryRemove(connectionId, out _);
    }

    public IReadOnlyCollection<Guid> WatchedWorkspaces()
    {
        var watched = new HashSet<Guid>();

        foreach (var set in _byConnection.Values)
        {
            lock (set)
            {
                watched.UnionWith(set);
            }
        }

        return watched;
    }
}
