using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;
using DevHangar.Core.Operations;
using DevHangar.Core.Tests.Fakes;

namespace DevHangar.Core.Tests.Operations;

public class WorkspaceStatusReconcilerTests
{
    private readonly FakeWorkspaceStore _workspaces = new();
    private readonly FakeContainerEngine _containers = new();
    private readonly FakeOperationEvents _events = new();
    private readonly WorkspaceStatusReconciler _reconciler;

    public WorkspaceStatusReconcilerTests()
    {
        _reconciler = new WorkspaceStatusReconciler(_workspaces, _containers, _events);
    }

    [Fact]
    public async Task Reconcile_WhenContainerWasStoppedByHand_MarksWorkspaceStopped()
    {
        var workspace = AddWorkspace(WorkspaceStatus.Running);
        _containers.Existing = new ContainerInfo("c1", "devhangar-demo", "exited");

        await _reconciler.ReconcileAsync(workspace.Id, CancellationToken.None);

        Assert.Equal(WorkspaceStatus.Stopped, workspace.Status);
        Assert.Equal(["Stopped"], _events.Statuses);
    }

    [Fact]
    public async Task Reconcile_WhenContainerWasStartedByHand_MarksWorkspaceRunning()
    {
        var workspace = AddWorkspace(WorkspaceStatus.Stopped);
        _containers.Existing = new ContainerInfo("c1", "devhangar-demo", "running");

        await _reconciler.ReconcileAsync(workspace.Id, CancellationToken.None);

        Assert.Equal(WorkspaceStatus.Running, workspace.Status);
    }

    [Fact]
    public async Task Reconcile_WhenRunningWorkspaceLostItsContainer_MarksStoppedWithAMessage()
    {
        var workspace = AddWorkspace(WorkspaceStatus.Running);

        await _reconciler.ReconcileAsync(workspace.Id, CancellationToken.None);

        Assert.Equal(WorkspaceStatus.Stopped, workspace.Status);
        Assert.NotNull(workspace.StatusMessage);
    }

    [Theory]
    [InlineData(WorkspaceStatus.Building)]
    [InlineData(WorkspaceStatus.Cloning)]
    [InlineData(WorkspaceStatus.Deleting)]
    [InlineData(WorkspaceStatus.NeedsConfig)]
    public async Task Reconcile_WhileAnOperationOwnsTheStatus_ChangesNothing(WorkspaceStatus status)
    {
        var workspace = AddWorkspace(status);
        _containers.Existing = new ContainerInfo("c1", "devhangar-demo", "running");

        await _reconciler.ReconcileAsync(workspace.Id, CancellationToken.None);

        Assert.Equal(status, workspace.Status);
        Assert.Empty(_events.Statuses);
    }

    [Fact]
    public async Task Reconcile_WhenNothingChanged_PublishesNoEvent()
    {
        var workspace = AddWorkspace(WorkspaceStatus.Running);
        _containers.Existing = new ContainerInfo("c1", "devhangar-demo", "running");

        await _reconciler.ReconcileAsync(workspace.Id, CancellationToken.None);

        Assert.Empty(_events.Statuses);
    }

    private Workspace AddWorkspace(WorkspaceStatus status)
    {
        var workspace = new Workspace { Slug = "demo", Status = status };
        _workspaces.Add(workspace);

        return workspace;
    }
}
