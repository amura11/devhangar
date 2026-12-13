using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;

namespace DevHangar.Core.Stats;

public sealed class StatsPublisher(
    IStatsSubscriptions subscriptions,
    IWorkspaceStore workspaces,
    IContainerEngine containers,
    IOperationEvents events)
{
    /// <summary>
    /// Publishes one stats tick for each watched workspace that is running. Returns how many were published.
    /// </summary>
    public async Task<int> PublishAsync(CancellationToken cancellationToken)
    {
        var published = 0;

        foreach (var workspaceId in subscriptions.WatchedWorkspaces())
        {
            var workspace = await workspaces.FindByIdAsync(workspaceId, cancellationToken);

            if (workspace is null || workspace.Status != WorkspaceStatus.Running)
            {
                continue;
            }

            var container = await containers.FindWorkspaceContainerAsync(workspaceId, cancellationToken);

            if (container is null)
            {
                continue;
            }

            var usage = await containers.GetUsageAsync(container.Id, cancellationToken);
            await events.WorkspaceStatsAsync(workspaceId, usage);
            published++;
        }

        return published;
    }
}
