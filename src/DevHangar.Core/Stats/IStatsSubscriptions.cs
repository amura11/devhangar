namespace DevHangar.Core.Stats;

/// <summary>
/// Tracks which workspaces have a browser watching their stats, so stats are only collected while someone looks (design §9).
/// </summary>
public interface IStatsSubscriptions
{
    void Subscribe(string connectionId, Guid workspaceId);

    void Unsubscribe(string connectionId, Guid workspaceId);

    void RemoveConnection(string connectionId);

    IReadOnlyCollection<Guid> WatchedWorkspaces();
}
