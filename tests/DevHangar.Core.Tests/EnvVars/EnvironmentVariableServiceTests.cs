using DevHangar.Core.Domain;
using DevHangar.Core.EnvVars;
using DevHangar.Core.Tests.Fakes;
using Microsoft.Extensions.Time.Testing;

namespace DevHangar.Core.Tests.EnvVars;

public class EnvironmentVariableServiceTests
{
    private readonly FakeEnvironmentVariableStore _store = new();
    private readonly FakeWorkspaceStore _workspaces = new();
    private readonly FakeContainerEngine _containers = new();
    private readonly ReversingSecretProtector _protector = new();
    private readonly EnvironmentVariableService _service;
    private readonly Workspace _workspace = new() { Slug = "demo", DisplayName = "demo", RepoUrl = "u" };

    public EnvironmentVariableServiceTests()
    {
        _workspaces.Add(_workspace);
        var resolver = new EnvironmentResolver(_store, _protector);
        var applier = new EnvironmentApplier(resolver, _containers);
        _service = new EnvironmentVariableService(_store, _workspaces, _containers, applier, _protector, new FakeTimeProvider());
    }

    [Fact]
    public async Task Create_APlainVariable_IsStoredAndShown()
    {
        var created = await _service.CreateAsync(null, new SaveEnvVarCommand("EDITOR", "vim", false), CancellationToken.None);

        Assert.Equal("vim", created.Value);
        Assert.Equal("vim", _store.Items.Single().Value);
    }

    [Fact]
    public async Task Create_ASecret_IsEncryptedAndNeverReturned()
    {
        var created = await _service.CreateAsync(null, new SaveEnvVarCommand("TOKEN", "hunter2", true), CancellationToken.None);

        Assert.Null(created.Value);
        Assert.True(created.IsSecret);
        Assert.NotEqual("hunter2", _store.Items.Single().Value);

        var listed = await _service.ListAsync(null, CancellationToken.None);
        Assert.Null(listed.Single().Value);
    }

    [Theory]
    [InlineData("1BAD", "v", false)]
    [InlineData("OK", "a\0b", false)]
    [InlineData("OK", "", true)]
    public async Task Create_WithInvalidInput_IsRejected(string name, string value, bool secret)
    {
        var failure = await Assert.ThrowsAsync<DevHangarException>(
            () => _service.CreateAsync(null, new SaveEnvVarCommand(name, value, secret), CancellationToken.None));

        Assert.Equal(DevHangarErrorKind.Invalid, failure.Kind);
    }

    [Fact]
    public async Task Create_ADuplicateInTheSameScope_ConflictsButTheSameNameInAnotherScopeIsFine()
    {
        await _service.CreateAsync(null, new SaveEnvVarCommand("A", "1", false), CancellationToken.None);

        var failure = await Assert.ThrowsAsync<DevHangarException>(
            () => _service.CreateAsync(null, new SaveEnvVarCommand("A", "2", false), CancellationToken.None));
        Assert.Equal(DevHangarErrorKind.Conflict, failure.Kind);

        await _service.CreateAsync("demo", new SaveEnvVarCommand("A", "override", false), CancellationToken.None);
    }

    [Fact]
    public async Task Update_ASecretWithoutAValue_KeepsTheSecret()
    {
        var created = await _service.CreateAsync(null, new SaveEnvVarCommand("TOKEN", "hunter2", true), CancellationToken.None);

        await _service.UpdateAsync(created.Id, new UpdateEnvVarCommand(null, true), CancellationToken.None);

        Assert.Equal("hunter2", _protector.Unprotect(_store.Items.Single().Value));
    }

    [Fact]
    public async Task Update_MakingASecretVisible_NeedsTheValueRetyped()
    {
        var created = await _service.CreateAsync(null, new SaveEnvVarCommand("TOKEN", "hunter2", true), CancellationToken.None);

        await Assert.ThrowsAsync<DevHangarException>(
            () => _service.UpdateAsync(created.Id, new UpdateEnvVarCommand(null, false), CancellationToken.None));

        var updated = await _service.UpdateAsync(created.Id, new UpdateEnvVarCommand("new", false), CancellationToken.None);
        Assert.Equal("new", updated.Value);
    }

    [Fact]
    public async Task Update_MarkingAPlainVariableSecret_EncryptsItsExistingValue()
    {
        var created = await _service.CreateAsync(null, new SaveEnvVarCommand("KEY", "abc", false), CancellationToken.None);

        var updated = await _service.UpdateAsync(created.Id, new UpdateEnvVarCommand(null, true), CancellationToken.None);

        Assert.Null(updated.Value);
        Assert.Equal("abc", _protector.Unprotect(_store.Items.Single().Value));
    }

    [Fact]
    public async Task GetEffective_LaysWorkspaceVariablesOverGlobalOnesAndMasksSecrets()
    {
        await _service.CreateAsync(null, new SaveEnvVarCommand("SHARED", "global", false), CancellationToken.None);
        await _service.CreateAsync(null, new SaveEnvVarCommand("ONLY_GLOBAL", "g", false), CancellationToken.None);
        await _service.CreateAsync(null, new SaveEnvVarCommand("TOKEN", "secret", true), CancellationToken.None);
        await _service.CreateAsync("demo", new SaveEnvVarCommand("SHARED", "mine", false), CancellationToken.None);
        await _service.CreateAsync("demo", new SaveEnvVarCommand("ONLY_MINE", "m", false), CancellationToken.None);

        var effective = await _service.GetEffectiveAsync("demo", CancellationToken.None);

        Assert.Equal(
            [
                ("ONLY_GLOBAL", EnvVarSource.Global, "g"),
                ("ONLY_MINE", EnvVarSource.Workspace, "m"),
                ("SHARED", EnvVarSource.OverridesGlobal, "mine"),
                ("TOKEN", EnvVarSource.Global, null),
            ],
            effective.Select(variable => (variable.Name, variable.Source, variable.Value)));
    }

    [Fact]
    public async Task ApplyToRunning_WhenTheWorkspaceIsStopped_Conflicts()
    {
        var failure = await Assert.ThrowsAsync<DevHangarException>(() => _service.ApplyToRunningAsync("demo", CancellationToken.None));

        Assert.Equal(DevHangarErrorKind.Conflict, failure.Kind);
    }

    [Fact]
    public async Task ApplyToRunning_WritesTheVariablesIntoTheContainer()
    {
        _containers.Existing = new(Id: "c1", Name: "devhangar-demo", State: "running");
        await _service.CreateAsync("demo", new SaveEnvVarCommand("TOKEN", "it's", true), CancellationToken.None);

        await _service.ApplyToRunningAsync("demo", CancellationToken.None);

        var call = Assert.Single(_containers.ExecCalls);
        Assert.Equal("export TOKEN='it'\\''s'\n", call.StandardInput?.Split('\n', 2)[1]);
        Assert.DoesNotContain("it's", string.Join(' ', call.Command), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ApplyToRunning_WhenWritingFails_ReportsIt()
    {
        _containers.Existing = new(Id: "c1", Name: "devhangar-demo", State: "running");
        _containers.ExecExitCode = 1;
        await _service.CreateAsync("demo", new SaveEnvVarCommand("A", "1", false), CancellationToken.None);

        await Assert.ThrowsAsync<DevHangarException>(() => _service.ApplyToRunningAsync("demo", CancellationToken.None));
    }
}
