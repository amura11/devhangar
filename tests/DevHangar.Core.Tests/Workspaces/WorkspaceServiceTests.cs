using DevHangar.Core.Domain;
using DevHangar.Core.Tests.Fakes;
using DevHangar.Core.Workspaces;
using Microsoft.Extensions.Time.Testing;

namespace DevHangar.Core.Tests.Workspaces;

public class WorkspaceServiceTests
{
    private readonly FakeWorkspaceStore _workspaces = new();
    private readonly FakeTemplateStore _templates = new();
    private readonly FakeConfigStore _configStore = new();
    private readonly FakeHostKeyService _hostKeys = new();
    private readonly FakeOperationStore _operations = new();
    private readonly FakeOperationScheduler _scheduler = new();
    private readonly WorkspaceService _service;

    public WorkspaceServiceTests()
    {
        _service = new WorkspaceService(
            _workspaces,
            _templates,
            new FakeCredentialStore(),
            _hostKeys,
            _configStore,
            new FakeDevcontainerCli(),
            _operations,
            new FakeSettingsStore(),
            new FakeWorkspaceFileSystem(),
            _scheduler,
            new DevHangarOptions { DataDir = "/data", SshPort = 0 },
            new FakeTimeProvider());
    }

    [Fact]
    public async Task Create_WithRepoUrlOnly_UsesSlugFromRepoAndQueuesCreateOperation()
    {
        var command = new CreateWorkspaceCommand("git@github.com:amura11/demo.git", null, null);

        var created = await _service.CreateAsync(command, CancellationToken.None);

        Assert.Equal("amura11-demo", created.Workspace.Slug);
        Assert.Equal(OperationKind.Create, created.Operation.Kind);
        Assert.Contains(created.Operation.Id, _scheduler.Enqueued);
    }

    [Fact]
    public async Task Create_WhenSuggestedSlugIsTaken_AddsNumericSuffix()
    {
        var command = new CreateWorkspaceCommand("git@github.com:amura11/demo.git", null, null);
        await _service.CreateAsync(command, CancellationToken.None);

        var second = await _service.CreateAsync(command, CancellationToken.None);

        Assert.Equal("amura11-demo-2", second.Workspace.Slug);
    }

    [Fact]
    public async Task Create_WhenExplicitNameIsTaken_ThrowsConflict()
    {
        var command = new CreateWorkspaceCommand("git@github.com:amura11/demo.git", null, "mine");
        await _service.CreateAsync(command, CancellationToken.None);

        var exception = await Assert.ThrowsAsync<DevHangarException>(() => _service.CreateAsync(command, CancellationToken.None));

        Assert.Equal(DevHangarErrorKind.Conflict, exception.Kind);
    }

    [Theory]
    [InlineData("")]
    [InlineData("--upload-pack=evil")]
    [InlineData("has space")]
    public async Task Create_WithInvalidRepoUrl_ThrowsInvalid(string repoUrl)
    {
        var command = new CreateWorkspaceCommand(repoUrl, null, null);

        var exception = await Assert.ThrowsAsync<DevHangarException>(() => _service.CreateAsync(command, CancellationToken.None));

        Assert.Equal(DevHangarErrorKind.Invalid, exception.Kind);
    }

    [Fact]
    public async Task QueueAction_ForRestart_QueuesStopThenStart()
    {
        var created = await _service.CreateAsync(new CreateWorkspaceCommand("https://example.com/o/r", null, null), CancellationToken.None);
        _scheduler.Enqueued.Clear();

        var last = await _service.QueueActionAsync(created.Workspace.Slug, WorkspaceAction.Restart, CancellationToken.None);

        Assert.Equal(OperationKind.Start, last.Kind);
        Assert.Equal(2, _scheduler.Enqueued.Count);
    }

    [Fact]
    public async Task Create_WithTemplate_CopiesTemplateIntoDetachedConfig()
    {
        var template = new Template { Slug = "node", Name = "Node" };
        _templates.Items.Add(template);
        _configStore.Files["templates/node"] = "{ \"image\": \"node\" }";
        var command = new CreateWorkspaceCommand("https://example.com/o/r", null, null, template.Id);

        var created = await _service.CreateAsync(command, CancellationToken.None);

        Assert.Equal(ConfigSource.Detached, created.Workspace.ConfigSource);
        Assert.Equal(template.Id, created.Workspace.TemplateId);
        Assert.Contains("workspaces/o-r", _configStore.Files.Keys);
    }

    [Fact]
    public async Task Create_WhenSshHostIsNotTrusted_ThrowsInvalid()
    {
        _hostKeys.UsesSsh = true;
        _hostKeys.Trusted = false;
        var command = new CreateWorkspaceCommand("git@example.com:o/r.git", null, null);

        var exception = await Assert.ThrowsAsync<DevHangarException>(() => _service.CreateAsync(command, CancellationToken.None));

        Assert.Equal(DevHangarErrorKind.Invalid, exception.Kind);
    }

    [Fact]
    public async Task Create_WithUnknownCredential_ThrowsNotFound()
    {
        var command = new CreateWorkspaceCommand("https://example.com/o/r", null, null, null, Guid.NewGuid());

        var exception = await Assert.ThrowsAsync<DevHangarException>(() => _service.CreateAsync(command, CancellationToken.None));

        Assert.Equal(DevHangarErrorKind.NotFound, exception.Kind);
    }

    [Fact]
    public async Task QueueAction_ForRebuildNoCache_MarksTheOperationNoCache()
    {
        var created = await _service.CreateAsync(new CreateWorkspaceCommand("https://example.com/o/r", null, null), CancellationToken.None);

        var operation = await _service.QueueActionAsync(created.Workspace.Slug, WorkspaceAction.RebuildNoCache, CancellationToken.None);

        Assert.Equal(OperationKind.Rebuild, operation.Kind);
        Assert.True(operation.NoCache);
    }

    [Fact]
    public async Task Create_WithoutRepoFolder_NamesFolderAfterRepo()
    {
        var command = new CreateWorkspaceCommand("git@github.com:amura11/demo.git", null, null);

        var created = await _service.CreateAsync(command, CancellationToken.None);

        Assert.Equal("demo", created.Workspace.RepoFolder);
    }

    [Fact]
    public async Task Create_WithRepoFolder_UsesIt()
    {
        var command = new CreateWorkspaceCommand("git@github.com:amura11/demo.git", null, null, RepoFolder: "demo-feature");

        var created = await _service.CreateAsync(command, CancellationToken.None);

        Assert.Equal("demo-feature", created.Workspace.RepoFolder);
    }

    [Fact]
    public async Task Create_WithReservedRepoFolder_ThrowsInvalidAndSavesNothing()
    {
        var command = new CreateWorkspaceCommand("git@github.com:amura11/demo.git", null, null, RepoFolder: "ops");

        var exception = await Assert.ThrowsAsync<DevHangarException>(() => _service.CreateAsync(command, CancellationToken.None));

        Assert.Equal(DevHangarErrorKind.Invalid, exception.Kind);
        Assert.Empty(_scheduler.Enqueued);
    }

    [Fact]
    public async Task Duplicate_WithoutRepoFolder_KeepsSourceFolder()
    {
        var command = new CreateWorkspaceCommand("git@github.com:amura11/demo.git", null, null, RepoFolder: "custom");
        var source = await _service.CreateAsync(command, CancellationToken.None);

        var copy = await _service.DuplicateAsync(source.Workspace.Slug, null, null, CancellationToken.None);

        Assert.Equal("custom", copy.Workspace.RepoFolder);
    }

    [Fact]
    public async Task Duplicate_WithRepoFolder_UsesIt()
    {
        var source = await _service.CreateAsync(new CreateWorkspaceCommand("git@github.com:amura11/demo.git", null, null), CancellationToken.None);

        var copy = await _service.DuplicateAsync(source.Workspace.Slug, null, "demo-2", CancellationToken.None);

        Assert.Equal("demo-2", copy.Workspace.RepoFolder);
    }

    [Fact]
    public async Task QueueRenameRepoFolder_WithValidName_QueuesOperationWithTheNewName()
    {
        var created = await _service.CreateAsync(new CreateWorkspaceCommand("git@github.com:amura11/demo.git", null, null), CancellationToken.None);

        var operation = await _service.QueueRenameRepoFolderAsync(created.Workspace.Slug, "demo-feature", CancellationToken.None);

        Assert.Equal(OperationKind.RenameRepoFolder, operation.Kind);
        Assert.Equal("demo-feature", operation.NewRepoFolder);
        Assert.Equal("demo", created.Workspace.RepoFolder);
        Assert.Contains(operation.Id, _scheduler.Enqueued);
    }

    [Theory]
    [InlineData("demo")]
    [InlineData("ops")]
    [InlineData("../escape")]
    public async Task QueueRenameRepoFolder_WithSameOrUnsafeName_ThrowsInvalid(string requested)
    {
        var created = await _service.CreateAsync(new CreateWorkspaceCommand("git@github.com:amura11/demo.git", null, null), CancellationToken.None);

        var exception = await Assert.ThrowsAsync<DevHangarException>(() => _service.QueueRenameRepoFolderAsync(created.Workspace.Slug, requested, CancellationToken.None));

        Assert.Equal(DevHangarErrorKind.Invalid, exception.Kind);
    }

    [Fact]
    public async Task Get_WhenWorkspaceDoesNotExist_ThrowsNotFound()
    {
        var exception = await Assert.ThrowsAsync<DevHangarException>(() => _service.GetAsync("missing", CancellationToken.None));

        Assert.Equal(DevHangarErrorKind.NotFound, exception.Kind);
    }
}
