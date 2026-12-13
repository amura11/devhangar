using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;
using DevHangar.Core.Workspaces;

namespace DevHangar.Core.Operations;

/// <summary>
/// Starts workspaces marked auto-start that are not running, for example after the host rebooted.
/// </summary>
public sealed class AutoStarter(
    IWorkspaceStore workspaces,
    WorkspaceStatusReconciler reconciler,
    IWorkspaceService workspaceService)
{
    public async Task<int> StartAsync(CancellationToken cancellationToken)
    {
        await reconciler.ReconcileAllAsync(cancellationToken);

        var all = await workspaces.ListAsync(cancellationToken);
        var toStart = all.Where(NeedsAutoStart).ToList();

        foreach (var workspace in toStart)
        {
            await workspaceService.QueueActionAsync(workspace.Slug, WorkspaceAction.Start, cancellationToken, "Auto-started.");
        }

        return toStart.Count;
    }

    private static bool NeedsAutoStart(Workspace workspace)
    {
        return workspace.AutoStart && workspace.Status == WorkspaceStatus.Stopped;
    }
}
