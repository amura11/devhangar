using DevHangar.Core.Domain;
using DevHangar.Core.Tests.Fakes;
using DevHangar.Core.Updates;
using Microsoft.Extensions.Time.Testing;

namespace DevHangar.Core.Tests.Updates;

public sealed class UpdateServiceTests : IDisposable
{
    private readonly string _dataDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
    private readonly FakeSelfUpdateHost _host = new();
    private readonly FakeRegistryClient _registry = new();
    private readonly FakeSettingsStore _settings = new();
    private readonly FakeOperationStore _operations = new();
    private readonly FakeDatabaseBackup _backup = new();
    private readonly UpdateCache _cache = new();
    private readonly FakeTimeProvider _time = new();
    private readonly UpdateService _service;

    public UpdateServiceTests()
    {
        Directory.CreateDirectory(_dataDir);
        var options = new DevHangarOptions { DataDir = _dataDir, Version = "1.0.0" };
        _service = CreateService(options);
    }

    private UpdateService CreateService(DevHangarOptions options)
    {
        return new UpdateService(options, _host, _registry, _settings, _operations, _backup, _cache, _time);
    }

    public void Dispose()
    {
        Directory.Delete(_dataDir, recursive: true);
    }

    [Fact]
    public async Task Check_WhenTheRegistryHasADifferentDigest_ReportsAnUpdate()
    {
        _registry.Digest = "sha256:new";

        var status = await _service.CheckAsync(CancellationToken.None);

        Assert.True(status.LastCheck?.UpdateAvailable);
        Assert.Equal("sha256:new", status.LastCheck?.LatestDigest);
    }

    [Fact]
    public async Task Check_WhenTheDigestMatches_ReportsUpToDate()
    {
        var status = await _service.CheckAsync(CancellationToken.None);

        Assert.False(status.LastCheck?.UpdateAvailable);
    }

    [Fact]
    public async Task Check_WhenTheRegistryIsUnreachable_ReportsTheErrorInsteadOfThrowing()
    {
        _registry.Throws = true;

        var status = await _service.CheckAsync(CancellationToken.None);

        Assert.Null(status.LastCheck?.UpdateAvailable);
        Assert.Contains("connection refused", status.LastCheck?.Error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Check_WhenTheNewImageWasAlreadyPulledByHand_ReportsAnUpdate()
    {
        _host.Self = _host.Self! with { NewerImagePulled = true };

        var status = await _service.CheckAsync(CancellationToken.None);

        Assert.True(status.LastCheck?.UpdateAvailable);
    }

    [Fact]
    public async Task Check_WhenTheNewImageIsAlreadyPulledAndTheRegistryIsDown_StillReportsAnUpdate()
    {
        _host.Self = _host.Self! with { NewerImagePulled = true };
        _registry.Throws = true;

        var status = await _service.CheckAsync(CancellationToken.None);

        Assert.True(status.LastCheck?.UpdateAvailable);
        Assert.Null(status.LastCheck?.Error);
    }

    [Fact]
    public async Task Check_WhenTheImageWasBuiltLocally_CannotTell()
    {
        _host.Self = _host.Self! with { LocalDigests = [] };

        var status = await _service.CheckAsync(CancellationToken.None);

        Assert.Null(status.LastCheck?.UpdateAvailable);
        Assert.NotNull(status.LastCheck?.Error);
    }

    [Fact]
    public async Task GetStatus_OutsideAContainer_SaysWhyItCannotUpdate()
    {
        _host.Self = null;

        var status = await _service.GetStatusAsync(CancellationToken.None);

        Assert.False(status.CanSelfUpdate);
        Assert.NotNull(status.Reason);
        Assert.Equal("1.0.0", status.Version);
    }

    [Fact]
    public async Task Check_WithSelfUpdateTurnedOff_StillLooksForANewVersion()
    {
        var service = CreateService(new DevHangarOptions { DataDir = _dataDir, SelfUpdateEnabled = false });
        _registry.Digest = "sha256:new";

        var status = await service.CheckAsync(CancellationToken.None);

        Assert.True(status.LastCheck?.UpdateAvailable);
        Assert.False(status.CanSelfUpdate);
        Assert.Contains("DEVHANGAR_SELF_UPDATE", status.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public async Task StartUpdate_WithSelfUpdateTurnedOff_IsRefusedBeforeTouchingAnything()
    {
        var service = CreateService(new DevHangarOptions { DataDir = _dataDir, SelfUpdateEnabled = false });

        var failure = await Assert.ThrowsAsync<DevHangarException>(() => service.StartUpdateAsync(CancellationToken.None));

        Assert.Equal(DevHangarErrorKind.Conflict, failure.Kind);
        Assert.Empty(_backup.Files);
        Assert.Empty(_host.Launches);
    }

    [Fact]
    public async Task StartUpdate_BacksUpPullsTheUpdaterAndLaunchesIt()
    {
        await _service.StartUpdateAsync(CancellationToken.None);

        Assert.Single(_backup.Files);
        Assert.Equal(["ghcr.io/o/devhangar-updater:latest"], _host.Pulled);

        var launch = Assert.Single(_host.Launches);
        Assert.Equal("self-id", launch.TargetContainerId);
        Assert.Equal("ghcr.io/o/devhangar:latest", launch.Image);
        Assert.Equal(_dataDir, launch.DataDirectory);
        Assert.Equal(Path.Combine(_dataDir, "updates"), launch.BakedDirectory);
    }

    [Fact]
    public async Task StartUpdate_WhileOperationsRun_IsRefusedBeforeTouchingAnything()
    {
        _operations.Items.Add(new Operation { State = OperationState.Running, LogPath = "/log" });

        var failure = await Assert.ThrowsAsync<DevHangarException>(() => _service.StartUpdateAsync(CancellationToken.None));

        Assert.Equal(DevHangarErrorKind.Conflict, failure.Kind);
        Assert.Empty(_backup.Files);
        Assert.Empty(_host.Launches);
    }

    [Fact]
    public async Task StartUpdate_WhileAnUpdateIsRunning_IsRefused()
    {
        _host.UpdaterRunning = true;

        await Assert.ThrowsAsync<DevHangarException>(() => _service.StartUpdateAsync(CancellationToken.None));

        Assert.Empty(_host.Launches);
    }

    [Fact]
    public async Task StartUpdate_KeepsOnlyTheNewestBackups()
    {
        for (var index = 0; index < 7; index++)
        {
            _time.Advance(TimeSpan.FromMinutes(1));
            _backup.Files.Clear();
            await _service.StartUpdateAsync(CancellationToken.None);
        }

        var remaining = Directory.GetFiles(Path.Combine(_dataDir, "backups"));

        Assert.Equal(5, remaining.Length);
    }

    [Fact]
    public async Task Settings_DefaultToNotifyOnly()
    {
        var settings = await _service.GetSettingsAsync(CancellationToken.None);

        Assert.True(settings.CheckEnabled);
        Assert.False(settings.AutoUpdateEnabled);
    }

    [Fact]
    public async Task SaveSettings_WithAnInvalidHour_IsRejected()
    {
        var invalid = new UpdateSettings(true, true, 25, 3);

        await Assert.ThrowsAsync<DevHangarException>(() => _service.SaveSettingsAsync(invalid, CancellationToken.None));
    }

    [Fact]
    public async Task SaveSettings_RoundTrips()
    {
        var wanted = new UpdateSettings(true, true, 1, 6);

        await _service.SaveSettingsAsync(wanted, CancellationToken.None);

        Assert.Equal(wanted, await _service.GetSettingsAsync(CancellationToken.None));
    }
}
