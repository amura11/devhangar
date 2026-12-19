using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;
using DevHangar.Core.EnvVars;
using DevHangar.Core.Git;
using DevHangar.Core.Operations;
using DevHangar.Core.Tests.Fakes;
using DevHangar.Core.Workspaces;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace DevHangar.Core.Tests.Operations;

public class OperationRunnerTests
{
    private readonly FakeWorkspaceStore _workspaces = new();
    private readonly FakeOperationStore _operations = new();
    private readonly FakeWorkspaceFileSystem _fileSystem = new();
    private readonly FakeConfigStore _configStore = new();
    private readonly FakeCredentialStore _credentials = new();
    private readonly FakeGitClient _git = new();
    private readonly FakeDevcontainerCli _devcontainer = new();
    private readonly FakeContainerEngine _containers = new();
    private readonly FakeOperationEvents _events = new();
    private readonly FakeEnvironmentVariableStore _environment = new();
    private readonly OperationRunner _runner;

    public OperationRunnerTests()
    {
        _runner = new OperationRunner(
            _workspaces,
            _operations,
            _fileSystem,
            _configStore,
            _git,
            new GitAuthProvider(_credentials, new ReversingSecretProtector()),
            new GitIdentityApplier(_devcontainer, new FakeSettingsStore(), _fileSystem),
            new EnvironmentResolver(_environment, new ReversingSecretProtector()),
            new EnvironmentApplier(new EnvironmentResolver(_environment, new ReversingSecretProtector()), _containers),
            _devcontainer,
            _containers,
            _events,
            new FakeTimeProvider(),
            NullLogger<OperationRunner>.Instance);
    }

    [Fact]
    public async Task Run_Create_PassesTheWorkspacesVariablesToUpAndWritesThemIntoTheContainer()
    {
        var operation = AddWorkspaceWithOperation(OperationKind.Create, out var workspace);
        _environment.Items.Add(new EnvironmentVariable { Name = "GLOBAL_ONE", Value = "g" });
        _environment.Items.Add(new EnvironmentVariable { WorkspaceId = workspace.Id, Name = "OWN", Value = "o" });
        _containers.Details = new ContainerDetails(new Dictionary<string, string>(), []);

        await _runner.RunAsync(operation.Id, CancellationToken.None);

        var request = Assert.Single(_devcontainer.UpRequests);
        Assert.Equal("g", request.Environment?["GLOBAL_ONE"]);
        Assert.Equal("o", request.Environment?["OWN"]);
        var write = Assert.Single(_containers.ExecCalls);
        Assert.Equal("root", write.User);
        Assert.Contains("export OWN='o'", write.StandardInput, StringComparison.Ordinal);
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
    public async Task Run_Create_WhenRepoHasNoConfig_WaitsForAConfigInsteadOfFailing()
    {
        _devcontainer.RepoHasConfig = false;
        var operation = AddWorkspaceWithOperation(OperationKind.Create, out var workspace);

        await _runner.RunAsync(operation.Id, CancellationToken.None);

        Assert.Equal(OperationState.Succeeded, operation.State);
        Assert.Equal(WorkspaceStatus.NeedsConfig, workspace.Status);
        Assert.Empty(_devcontainer.UpRequests);
    }

    [Fact]
    public async Task Run_Start_WithDetachedConfig_PassesTheConfigStorePathToTheCli()
    {
        var operation = AddWorkspaceWithOperation(OperationKind.Start, out var workspace);
        workspace.ConfigSource = ConfigSource.Detached;

        await _runner.RunAsync(operation.Id, CancellationToken.None);

        var request = _devcontainer.UpRequests.Single();
        Assert.Equal("/configs/workspaces/demo/devcontainer.json", request.ConfigPath);
        Assert.Empty(_fileSystem.Materialized);
    }

    [Fact]
    public async Task Run_Start_WithMaterializedDetachedConfig_CopiesConfigIntoRepoAndOmitsConfigPath()
    {
        var operation = AddWorkspaceWithOperation(OperationKind.Start, out var workspace);
        workspace.ConfigSource = ConfigSource.Detached;
        workspace.MaterializeDetached = true;

        await _runner.RunAsync(operation.Id, CancellationToken.None);

        Assert.Null(_devcontainer.UpRequests.Single().ConfigPath);
        Assert.Equal(["demo"], _fileSystem.Materialized);
    }

    [Fact]
    public async Task Run_Start_WithRepoConfig_OmitsConfigPath()
    {
        var operation = AddWorkspaceWithOperation(OperationKind.Start, out _);

        await _runner.RunAsync(operation.Id, CancellationToken.None);

        Assert.Null(_devcontainer.UpRequests.Single().ConfigPath);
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
    public async Task Run_Stop_WithComposeProject_StopsEveryService()
    {
        AddComposeProject();
        var operation = AddWorkspaceWithOperation(OperationKind.Stop, out _);

        await _runner.RunAsync(operation.Id, CancellationToken.None);

        Assert.Equal(["app-id", "db-id"], _containers.Stopped);
    }

    [Fact]
    public async Task Run_Delete_WithComposeProject_RemovesEveryServiceAndTheNetwork()
    {
        AddComposeProject();
        var operation = AddWorkspaceWithOperation(OperationKind.Delete, out _);

        await _runner.RunAsync(operation.Id, CancellationToken.None);

        Assert.Equal(["app-id", "db-id"], _containers.Removed);
        Assert.Equal(["demo_devcontainer"], _containers.RemovedNetworks);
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

    [Fact]
    public async Task Run_Delete_RemovesTheDetachedConfigInACommit()
    {
        _configStore.Files["workspaces/demo"] = "{}";
        var operation = AddWorkspaceWithOperation(OperationKind.Delete, out _);

        await _runner.RunAsync(operation.Id, CancellationToken.None);

        Assert.DoesNotContain("workspaces/demo", _configStore.Files.Keys);
        Assert.Contains("workspace(demo): delete", _configStore.Commits);
    }

    [Fact]
    public async Task Run_Rebuild_WithNoCache_PassesBuildWithoutCacheToTheCli()
    {
        var operation = AddWorkspaceWithOperation(OperationKind.Rebuild, out _);
        operation.NoCache = true;

        await _runner.RunAsync(operation.Id, CancellationToken.None);

        Assert.True(_devcontainer.UpRequests.Single().BuildWithoutCache);
    }

    [Fact]
    public async Task Run_Pull_FastForwardsUsingTheWorkspaceToken()
    {
        _fileSystem.Cloned = true;
        var credential = new GitCredential { Kind = CredentialKind.Token, Username = "bot", EncryptedSecret = new ReversingSecretProtector().Protect("tok") };
        _credentials.Items.Add(credential);
        var operation = AddWorkspaceWithOperation(OperationKind.Pull, out var workspace);
        workspace.CredentialId = credential.Id;
        workspace.Status = WorkspaceStatus.Running;

        await _runner.RunAsync(operation.Id, CancellationToken.None);

        Assert.Equal(1, _git.Pulls);
        Assert.Equal(new GitAuth("bot", "tok"), _git.AuthUsed.Single());
        Assert.Equal(WorkspaceStatus.Running, workspace.Status);
    }

    [Fact]
    public async Task Run_Pull_WhenRepoIsNotCloned_FailsWithoutChangingWorkspaceStatus()
    {
        var operation = AddWorkspaceWithOperation(OperationKind.Pull, out var workspace);
        workspace.Status = WorkspaceStatus.Stopped;

        await _runner.RunAsync(operation.Id, CancellationToken.None);

        Assert.Equal(OperationState.Failed, operation.State);
        Assert.Equal(WorkspaceStatus.Stopped, workspace.Status);
    }

    [Fact]
    public async Task Run_RenameRepoFolder_WhenRunning_MovesFolderRemovesServicesAndBringsUpFromNewPath()
    {
        AddComposeProject();
        var operation = AddWorkspaceWithOperation(OperationKind.RenameRepoFolder, out var workspace);
        operation.NewRepoFolder = "demo-app";
        workspace.Status = WorkspaceStatus.Running;

        await _runner.RunAsync(operation.Id, CancellationToken.None);

        Assert.Equal(["demo-app"], _fileSystem.MovedTo);
        Assert.Equal(["app-id", "db-id"], _containers.Removed);
        Assert.Equal("/data/workspaces/demo/demo-app", _devcontainer.UpRequests.Single().WorkspaceFolder);
        Assert.Equal("demo-app", workspace.RepoFolder);
        Assert.Equal(WorkspaceStatus.Running, workspace.Status);
    }

    [Fact]
    public async Task Run_RenameRepoFolder_WhenStopped_RemovesContainerAndStaysStopped()
    {
        _containers.Existing = new(Id: "container-1", Name: "devhangar-demo", State: "exited");
        var operation = AddWorkspaceWithOperation(OperationKind.RenameRepoFolder, out var workspace);
        operation.NewRepoFolder = "demo-app";
        workspace.Status = WorkspaceStatus.Stopped;

        await _runner.RunAsync(operation.Id, CancellationToken.None);

        Assert.Equal(["container-1"], _containers.Removed);
        Assert.Empty(_devcontainer.UpRequests);
        Assert.Equal("demo-app", workspace.RepoFolder);
        Assert.Equal(WorkspaceStatus.Stopped, workspace.Status);
    }

    [Fact]
    public async Task Run_RenameRepoFolder_WhenNeedsConfig_KeepsWaitingForConfig()
    {
        var operation = AddWorkspaceWithOperation(OperationKind.RenameRepoFolder, out var workspace);
        operation.NewRepoFolder = "demo-app";
        workspace.Status = WorkspaceStatus.NeedsConfig;

        await _runner.RunAsync(operation.Id, CancellationToken.None);

        Assert.Equal("demo-app", workspace.RepoFolder);
        Assert.Equal(WorkspaceStatus.NeedsConfig, workspace.Status);
    }

    private void AddComposeProject()
    {
        var app = new ComposeService("demo_devcontainer", "app", new ContainerInfo("app-id", "devhangar-demo", "running"), "app-image", true);
        var db = new ComposeService("demo_devcontainer", "db", new ContainerInfo("db-id", "demo_devcontainer-db-1", "running"), "postgres", false);

        _containers.Existing = app.Container;
        _containers.Services.Add(app);
        _containers.Services.Add(db);
    }

    private Operation AddWorkspaceWithOperation(OperationKind kind, out Workspace workspace)
    {
        workspace = new Workspace { Slug = "demo", DisplayName = "demo", RepoUrl = "https://example.com/o/demo", RepoFolder = "repo" };
        var operation = new Operation { WorkspaceId = workspace.Id, Kind = kind, LogPath = "/log" };

        _workspaces.Add(workspace);
        _operations.Add(operation);

        return operation;
    }
}
