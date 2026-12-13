using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;
using DevHangar.Core.Settings;
using DevHangar.Core.Workspaces;

namespace DevHangar.Core.Idle;

/// <summary>
/// One pass of the idle auto-stop policy: samples every running workspace and queues a stop for the idle ones.
/// </summary>
public sealed class IdleStopper(
    IWorkspaceStore workspaces,
    IContainerEngine containers,
    ISettingsService settings,
    IWorkspaceService workspaceService,
    IdlePolicy policy)
{
    public async Task<int> CheckAsync(CancellationToken cancellationToken)
    {
        var current = await settings.GetAsync(cancellationToken);

        if (!current.IdleStopEnabled)
        {
            return 0;
        }

        var all = await workspaces.ListAsync(cancellationToken);
        var stopped = 0;

        foreach (var workspace in all.Where(w => w.Status == WorkspaceStatus.Running))
        {
            if (await StopIfIdleAsync(workspace, current.IdleStopMinutes, cancellationToken))
            {
                stopped++;
            }
        }

        return stopped;
    }

    private async Task<bool> StopIfIdleAsync(Workspace workspace, int globalMinutes, CancellationToken cancellationToken)
    {
        var minutes = workspace.IdleStopMinutes ?? globalMinutes;

        if (minutes <= 0)
        {
            policy.Forget(workspace.Id);

            return false;
        }

        var container = await containers.FindWorkspaceContainerAsync(workspace.Id, cancellationToken);

        if (container is null)
        {
            return false;
        }

        var usage = await containers.GetUsageAsync(container.Id, cancellationToken);

        if (!policy.ShouldStop(workspace.Id, usage, minutes))
        {
            return false;
        }

        policy.Forget(workspace.Id);

        var reason = $"Stopped automatically after {minutes} minutes idle.";
        await workspaceService.QueueActionAsync(workspace.Slug, WorkspaceAction.Stop, cancellationToken, reason);

        return true;
    }
}
