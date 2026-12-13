using DevHangar.Core.Domain;
using DevHangar.Core.Operations;
using DevHangar.Core.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace DevHangar.Core.Tests.Operations;

public class OperationRunnerTests
{
    private readonly FakeWorkspaceStore _workspaces = new();
    private readonly FakeOperationStore _operations = new();
    private readonly FakeWorkspaceFileSystem _fileSystem = new();
    private readonly FakeGitClient _git = new();
    private readonly FakeDevcontainerCli _devcontainer = new();
    private readonly FakeContainerEngine _containers = new();
    private readonly FakeOperationEvents _events = new();
    private readonly OperationRunner _runner;

    public OperationRunnerTests()
    {
        _runner = new OperationRunner(
            _workspaces,
            _operations,
            _fileSystem,
            _git,
            _devcontainer,
            _containers,
            _events,
            new FakeTimeProvider(),
            NullLogger<OperationRunner>.Instance);
    }

    [Fact]
    public async Task Run_Create_ClonesBuildsRenamesContainerAndMarksRunning()
    {
        var operation = AddWorkspaceWithOperation(OperationKind.Create, out var workspace);

        await _runner.RunAsync(operation.Id, CancellationToken.None);

        Assert.Equal(OperationState.Succeeded, operation.State);
        Assert.Equal(WorkspaceStatus.Running, workspace.Status);
        Assert.Equal("devhangar-demo", workspace.ContainerName);
        Assert.Equal("/workspaces/demo", workspace.RemoteWorkspaceFolder);
        Assert.Equal(["Cloning", "Building", "Running"], _events.Statuses);
    }

    [Fact]
    public async Task Run_Create_WhenRepoAlreadyCloned_SkipsClone()
    {
        _fileSystem.Cloned = true;
        var operation = AddWorkspaceWithOperation(OperationKind.Create, out _);

        await _runner.RunAsync(operation.Id, CancellationToken.None);

        Assert.Empty(_git.ClonedUrls);
    }

    [Fact]
    public async Task Run_Create_WhenRepoHasNoDevcontainerConfig_FailsAndMarksWorkspaceError()
    {
        _devcontainer.RepoHasConfig = false;
        var operation = AddWorkspaceWithOperation(OperationKind.Create, out var workspace);

        await _runner.RunAsync(operation.Id, CancellationToken.None);

        Assert.Equal(OperationState.Failed, operation.State);
        Assert.Equal(WorkspaceStatus.Error, workspace.Status);
        Assert.Empty(_devcontainer.UpRequests);
    }

    [Fact]
    public async Task Run_Rebuild_RemovesExistingContainer()
    {
        var operation = AddWorkspaceWithOperation(OperationKind.Rebuild, out _);

        await _runner.RunAsync(operation.Id, CancellationToken.None);

        Assert.True(_devcontainer.UpRequests.Single().RemoveExistingContainer);
    }

    [Fact]
    public async Task Run_Stop_StopsContainerFoundByLabelAndMarksStopped()
    {
        _containers.Existing = new(Id: "container-1", Name: "devhangar-demo", State: "running");
        var operation = AddWorkspaceWithOperation(OperationKind.Stop, out var workspace);

        await _runner.RunAsync(operation.Id, CancellationToken.None);

        Assert.Equal(["container-1"], _containers.Stopped);
        Assert.Equal(WorkspaceStatus.Stopped, workspace.Status);
    }

    [Fact]
    public async Task Run_Delete_WithKeepFiles_RemovesContainerAndRecordButKeepsFiles()
    {
        _containers.Existing = new(Id: "container-1", Name: "devhangar-demo", State: "running");
        var operation = AddWorkspaceWithOperation(OperationKind.Delete, out var workspace);
        operation.KeepFiles = true;

        await _runner.RunAsync(operation.Id, CancellationToken.None);

        Assert.Equal(["container-1"], _containers.Removed);
        Assert.Empty(_fileSystem.DeletedWorkspaces);
        Assert.DoesNotContain(workspace, _workspaces.Items);
    }

    [Fact]
    public async Task Run_Delete_WithoutKeepFiles_DeletesWorkspaceFiles()
    {
        var operation = AddWorkspaceWithOperation(OperationKind.Delete, out _);

        await _runner.RunAsync(operation.Id, CancellationToken.None);

        Assert.Equal(["demo"], _fileSystem.DeletedWorkspaces);
    }

    private Operation AddWorkspaceWithOperation(OperationKind kind, out Workspace workspace)
    {
        workspace = new Workspace { Slug = "demo", DisplayName = "demo", RepoUrl = "https://example.com/o/demo" };
        var operation = new Operation { WorkspaceId = workspace.Id, Kind = kind, LogPath = "/log" };

        _workspaces.Add(workspace);
        _operations.Add(operation);

        return operation;
    }
}
