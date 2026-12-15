using DevHangar.Core.Domain;
using DevHangar.Core.Tests.Fakes;
using DevHangar.Core.Updates;
using Microsoft.Extensions.Time.Testing;

namespace DevHangar.Core.Tests.Updates;

public sealed class UpdateAutomationTests : IDisposable
{
    private readonly string _dataDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
    private readonly FakeSelfUpdateHost _host = new();
    private readonly FakeRegistryClient _registry = new() { Digest = "sha256:new" };
    private readonly FakeSettingsStore _settings = new();
    private readonly FakeOperationStore _operations = new();
    private readonly UpdateCache _cache = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 1, 1, 3, 0, 0, TimeSpan.Zero));
    private readonly UpdateService _service;
    private readonly UpdateAutomation _automation;

    public UpdateAutomationTests()
    {
        _time.SetLocalTimeZone(TimeZoneInfo.Utc);
        Directory.CreateDirectory(_dataDir);
        var options = new DevHangarOptions { DataDir = _dataDir };
        _service = new UpdateService(options, _host, _registry, _settings, _operations, new FakeDatabaseBackup(), _cache, _time);
        _automation = new UpdateAutomation(options, _service, _settings, _operations, _cache, _time);
    }

    public void Dispose()
    {
        Directory.Delete(_dataDir, recursive: true);
    }

    [Fact]
    public async Task Tick_ByDefault_ChecksButNeverInstalls()
    {
        await _automation.TickAsync(CancellationToken.None);

        Assert.True(_cache.Last?.UpdateAvailable);
        Assert.Empty(_host.Launches);
    }

    [Fact]
    public async Task Tick_WithAutoUpdateOnInsideTheWindow_Installs()
    {
        await EnableAutoUpdateAsync(2, 5);

        await _automation.TickAsync(CancellationToken.None);

        Assert.Single(_host.Launches);
    }

    [Fact]
    public async Task Tick_WithSelfUpdateTurnedOff_ChecksButNeverInstalls()
    {
        var options = new DevHangarOptions { DataDir = _dataDir, SelfUpdateEnabled = false };
        var service = new UpdateService(options, _host, _registry, _settings, _operations, new FakeDatabaseBackup(), _cache, _time);
        var automation = new UpdateAutomation(options, service, _settings, _operations, _cache, _time);
        await EnableAutoUpdateAsync(2, 5);

        await automation.TickAsync(CancellationToken.None);

        Assert.True(_cache.Last?.UpdateAvailable);
        Assert.Empty(_host.Launches);
    }

    [Fact]
    public async Task Tick_OutsideTheWindow_WaitsForIt()
    {
        await EnableAutoUpdateAsync(10, 12);

        await _automation.TickAsync(CancellationToken.None);

        Assert.Empty(_host.Launches);
    }

    [Fact]
    public async Task Tick_WhileOperationsRun_WaitsForThem()
    {
        await EnableAutoUpdateAsync(2, 5);
        _operations.Items.Add(new Operation { State = OperationState.Running, LogPath = "/log" });

        await _automation.TickAsync(CancellationToken.None);

        Assert.Empty(_host.Launches);
    }

    [Fact]
    public async Task Tick_AfterAnAttemptForTheSameVersion_DoesNotTryAgain()
    {
        await EnableAutoUpdateAsync(2, 5);

        await _automation.TickAsync(CancellationToken.None);
        await _automation.TickAsync(CancellationToken.None);

        Assert.Single(_host.Launches);
    }

    [Fact]
    public async Task Tick_WithCheckingTurnedOff_DoesNothing()
    {
        await _service.SaveSettingsAsync(new UpdateSettings(false, true, 0, 0), CancellationToken.None);

        await _automation.TickAsync(CancellationToken.None);

        Assert.Null(_cache.Last);
        Assert.Empty(_host.Launches);
    }

    private async Task EnableAutoUpdateAsync(int start, int end)
    {
        await _service.SaveSettingsAsync(new UpdateSettings(true, true, start, end), CancellationToken.None);
    }
}
