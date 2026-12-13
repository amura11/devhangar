using System.Collections.Concurrent;
using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Idle;

/// <summary>
/// Decides when a workspace has been idle long enough to stop (design §5.5). A workspace is idle while it has
/// no running exec sessions and its CPU stays below the threshold. Any activity restarts the clock.
/// </summary>
public sealed class IdlePolicy(TimeProvider timeProvider)
{
    public const double CpuThresholdPercent = 2.0;

    private readonly ConcurrentDictionary<Guid, DateTimeOffset> _idleSince = new();

    public bool ShouldStop(Guid workspaceId, ContainerUsage usage, int idleMinutes)
    {
        var isActive = usage.RunningExecs > 0 || usage.CpuPercent >= CpuThresholdPercent;

        if (isActive)
        {
            _idleSince.TryRemove(workspaceId, out _);

            return false;
        }

        var now = timeProvider.GetUtcNow();
        var since = _idleSince.GetOrAdd(workspaceId, now);

        return now - since >= TimeSpan.FromMinutes(idleMinutes);
    }

    public void Forget(Guid workspaceId)
    {
        _idleSince.TryRemove(workspaceId, out _);
    }
}
