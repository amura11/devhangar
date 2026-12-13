using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;
using DevHangar.Core.Tests.Fakes;
using DevHangar.Core.Workspaces;

namespace DevHangar.Core.Tests.Workspaces;

public class WorkspaceConfigServiceTests
{
    private readonly FakeWorkspaceStore _workspaces = new();
    private readonly FakeTemplateStore _templates = new();
    private readonly FakeConfigStore _configStore = new();
    private readonly FakeDevcontainerCli _devcontainer = new();
    private readonly WorkspaceConfigService _service;
    private readonly Workspace _workspace = new() { Slug = "demo", DisplayName = "demo", RepoUrl = "x" };

    public WorkspaceConfigServiceTests()
    {
        _workspaces.Add(_workspace);
        _service = new WorkspaceConfigService(_workspaces, _templates, _configStore, _devcontainer, new FakeWorkspaceFileSystem());
    }

    [Fact]
    public async Task SetSource_ToDetachedFromTemplate_CopiesTemplateAndSwitchesSource()
    {
        var template = new Template { Slug = "node", Name = "Node" };
        _templates.Items.Add(template);
        _configStore.Files["templates/node"] = "{}";
        var command = new SetConfigSourceCommand(ConfigSource.Detached, template.Id, false, null);

        await _service.SetSourceAsync("demo", command, CancellationToken.None);

        Assert.Equal(ConfigSource.Detached, _workspace.ConfigSource);
        Assert.Equal(template.Id, _workspace.TemplateId);
        Assert.Contains("workspaces/demo", _configStore.Files.Keys);
    }

    [Fact]
    public async Task SetSource_ToDetachedByCopyingRepoConfig_SavesRepoConfigInTheStore()
    {
        var command = new SetConfigSourceCommand(ConfigSource.Detached, null, true, null);

        await _service.SetSourceAsync("demo", command, CancellationToken.None);

        Assert.Equal("{ \"image\": \"repo\" }", _configStore.Files["workspaces/demo"]);
    }

    [Fact]
    public async Task SetSource_ToDetachedWithNothingToUse_ThrowsInvalid()
    {
        var command = new SetConfigSourceCommand(ConfigSource.Detached, null, false, null);

        var exception = await Assert.ThrowsAsync<DevHangarException>(() => _service.SetSourceAsync("demo", command, CancellationToken.None));

        Assert.Equal(DevHangarErrorKind.Invalid, exception.Kind);
    }

    [Fact]
    public async Task SetSource_ToDetachedAgain_ReusesTheExistingDetachedConfig()
    {
        _configStore.Files["workspaces/demo"] = "{}";
        var command = new SetConfigSourceCommand(ConfigSource.Detached, null, false, null);

        await _service.SetSourceAsync("demo", command, CancellationToken.None);

        Assert.Equal(ConfigSource.Detached, _workspace.ConfigSource);
        Assert.Empty(_configStore.Commits);
    }

    [Fact]
    public async Task SetSource_ToRepoWhenRepoHasNoConfig_ThrowsInvalid()
    {
        _devcontainer.RepoHasConfig = false;
        var command = new SetConfigSourceCommand(ConfigSource.Repo, null, false, null);

        var exception = await Assert.ThrowsAsync<DevHangarException>(() => _service.SetSourceAsync("demo", command, CancellationToken.None));

        Assert.Equal(DevHangarErrorKind.Invalid, exception.Kind);
    }

    [Fact]
    public async Task Save_WhenSourceIsRepo_ThrowsConflict()
    {
        var exception = await Assert.ThrowsAsync<DevHangarException>(() => _service.SaveAsync("demo", "{}", CancellationToken.None));

        Assert.Equal(DevHangarErrorKind.Conflict, exception.Kind);
    }

    [Fact]
    public async Task Save_WhenCliRejectsTheConfig_ThrowsInvalidAndDoesNotCommit()
    {
        _workspace.ConfigSource = ConfigSource.Detached;
        _devcontainer.Validation = new ConfigValidation(false, "bad image");

        var exception = await Assert.ThrowsAsync<DevHangarException>(() => _service.SaveAsync("demo", "{}", CancellationToken.None));

        Assert.Equal(DevHangarErrorKind.Invalid, exception.Kind);
        Assert.Empty(_configStore.Commits);
    }

    [Fact]
    public async Task Save_WhenValid_CommitsWithAGeneratedMessage()
    {
        _workspace.ConfigSource = ConfigSource.Detached;

        await _service.SaveAsync("demo", "{ \"image\": \"x\" }", CancellationToken.None);

        Assert.Equal(["workspace(demo): update devcontainer.json"], _configStore.Commits);
    }
}
