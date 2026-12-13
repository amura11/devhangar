using Docker.DotNet.Models;
using Microsoft.Extensions.Time.Testing;

namespace DevHangar.Updater.Tests;

public class UpdateRunnerTests
{
    private static readonly UpdateArguments Arguments = new("devhangar", null, null, null, TimeSpan.FromMinutes(1));

    private readonly FakeDockerHost _docker = new();
    private readonly FakeBakedConfigStore _baked = new();
    private readonly UpdateRunner _runner;

    public UpdateRunnerTests()
    {
        _runner = new UpdateRunner(_docker, _baked, new StringWriter(), new FakeTimeProvider());
    }

    [Fact]
    public async Task Run_WhenTheNewContainerIsHealthy_ReplacesTheOldOne()
    {
        var result = await _runner.RunAsync(Arguments, CancellationToken.None);

        Assert.Equal(UpdateState.Succeeded, result.State);
        Assert.Equal(
            [
                "pull:ghcr.io/o/devhangar:latest",
                "rename:old-container-id-0123456789->devhangar-previous",
                "stop:old-container-id-0123456789",
                "create:devhangar",
                "start:new-container",
                "remove:old-container-id-0123456789",
            ],
            _docker.Calls);
    }

    [Fact]
    public async Task Run_WhenTheNewContainerIsUnhealthy_RemovesItAndRestartsTheOldOne()
    {
        _docker.Healthy = false;

        var result = await _runner.RunAsync(Arguments, CancellationToken.None);

        Assert.Equal(UpdateState.RolledBack, result.State);
        Assert.Equal(
            [
                "stop:new-container",
                "remove:new-container",
                "rename:old-container-id-0123456789->devhangar",
                "start:old-container-id-0123456789",
            ],
            _docker.Calls.SkipWhile(call => call != "start:new-container").Skip(1));
        Assert.DoesNotContain("remove:old-container-id-0123456789", _docker.Calls);
    }

    [Fact]
    public async Task Run_WhenCreatingTheNewContainerFails_RollsBack()
    {
        _docker.CreateFails = true;

        var result = await _runner.RunAsync(Arguments, CancellationToken.None);

        Assert.Equal(UpdateState.RolledBack, result.State);
        Assert.Contains("port is already allocated", result.Message, StringComparison.Ordinal);
        Assert.Equal("start:old-container-id-0123456789", _docker.Calls.Last());
        Assert.Equal("rename:old-container-id-0123456789->devhangar", _docker.Calls[^2]);
    }

    [Fact]
    public async Task Run_WhenThePullBringsNothingNew_ChangesNothing()
    {
        _docker.ImageIdAfterPull = FakeDockerHost.OldImageId;

        var result = await _runner.RunAsync(Arguments, CancellationToken.None);

        Assert.Equal(UpdateState.UpToDate, result.State);
        Assert.Equal(["pull:ghcr.io/o/devhangar:latest"], _docker.Calls);
    }

    [Fact]
    public async Task Run_WithAnExplicitImage_PullsAndCreatesFromIt()
    {
        var arguments = Arguments with { Image = "ghcr.io/o/devhangar:1.2.0" };

        await _runner.RunAsync(arguments, CancellationToken.None);

        Assert.Equal("ghcr.io/o/devhangar:1.2.0", _docker.Created?.Image);
    }

    [Fact]
    public async Task Run_WhenDockerForgotTheOldImage_UsesTheSavedConfigToKeepOnlyUserSettings()
    {
        _docker.OldImageMissing = true;
        _docker.Current.Config.Env = ["TZ=UTC", "DEVHANGAR_VERSION=1.0.0"];
        _baked.Config = new Config { Env = ["DEVHANGAR_VERSION=1.0.0"] };

        var result = await _runner.RunAsync(Arguments, CancellationToken.None);

        Assert.Equal(UpdateState.Succeeded, result.State);
        Assert.Equal(["TZ=UTC"], _docker.Created?.Env);
    }

    [Fact]
    public async Task Run_WhenDockerForgotTheOldImageAndNothingWasSaved_StopsBeforeChangingAnything()
    {
        _docker.OldImageMissing = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() => _runner.RunAsync(Arguments, CancellationToken.None));

        Assert.Empty(_docker.Calls);
    }
}
