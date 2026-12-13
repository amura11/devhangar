using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;

namespace DevHangar.Core.Operations;

/// <summary>
/// Brings workspace status in line with what Docker reports, for changes made outside DevHangar such as
/// a manual `docker stop` (design §8). Statuses owned by a running operation are left alone.
/// </summary>
public sealed class WorkspaceStatusReconciler(
    IWorkspaceStore workspaces,
    IContainerEngine containers,
    IOperationEvents events)
{
    private static readonly WorkspaceStatus[] ReconcilableStatuses =
    [
        WorkspaceStatus.Running,
        WorkspaceStatus.Stopped,
        WorkspaceStatus.Error,
    ];

    public async Task ReconcileAllAsync(CancellationToken cancellationToken)
    {
        var all = await workspaces.ListAsync(cancellationToken);

        foreach (var workspace in all)
        {
            await ReconcileAsync(workspace.Id, cancellationToken);
        }
    }

    /// <summary>
    /// Looks at the container as it is now instead of trusting the event, so a late event cannot undo a newer state.
    /// </summary>
    public async Task ReconcileAsync(Guid workspaceId, CancellationToken cancellationToken)
    {
        var workspace = await workspaces.FindByIdAsync(workspaceId, cancellationToken);

        if (workspace is null || !ReconcilableStatuses.Contains(workspace.Status))
        {
            return;
        }

        var container = await containers.FindWorkspaceContainerAsync(workspaceId, cancellationToken);
        var (status, message) = Decide(workspace, container);

        if (status == workspace.Status && message == workspace.StatusMessage)
        {
            return;
        }

        workspace.Status = status;
        workspace.StatusMessage = message;

        await workspaces.SaveAsync(cancellationToken);
        await events.WorkspaceStatusChangedAsync(workspace.Id, status.ToString(), message);
    }

    private static (WorkspaceStatus Status, string? Message) Decide(Workspace workspace, ContainerInfo? container)
    {
        if (container is null)
        {
            return DecideWithoutContainer(workspace);
        }

        if (container.State == "running")
        {
            return (WorkspaceStatus.Running, null);
        }

        return (WorkspaceStatus.Stopped, null);
    }

    private static (WorkspaceStatus Status, string? Message) DecideWithoutContainer(Workspace workspace)
    {
        if (workspace.Status == WorkspaceStatus.Running)
        {
            return (WorkspaceStatus.Stopped, "The container no longer exists. Start the workspace to recreate it.");
        }

        return (workspace.Status, workspace.StatusMessage);
    }
}
