using DevHangar.Core.Checks;
using DevHangar.Core.Ssh;
using DevHangar.Core.Tests.Fakes;

namespace DevHangar.Core.Tests.Checks;

public class SelfCheckServiceTests
{
    private readonly FakeContainerEngine _containers = new();
    private readonly FakeDataDirectoryProbe _probe = new();
    private readonly FakeProcessRunner _processes = new();
    private readonly SelfCheckService _service;

    public SelfCheckServiceTests()
    {
        var options = new DevHangarOptions { DataDir = "/data" };
        _service = new SelfCheckService(_containers, _probe, _processes, options, new SshServerStatus());
    }

    [Fact]
    public async Task Run_WhenTheContainerSeesTheSentinel_PassesTheSamePathCheck()
    {
        _containers.ProbeResult = FakeDataDirectoryProbe.SentinelContent + "\n";

        var checks = await _service.RunAsync(CancellationToken.None);

        Assert.Equal(CheckStatus.Pass, SamePath(checks).Status);
        Assert.True(_probe.Removed);
    }

    [Fact]
    public async Task Run_WhenTheContainerSeesSomethingElse_FailsTheSamePathCheckWithAHint()
    {
        _containers.ProbeResult = "";

        var checks = await _service.RunAsync(CancellationToken.None);

        var check = SamePath(checks);
        Assert.Equal(CheckStatus.Fail, check.Status);
        Assert.Contains("same absolute path", check.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Run_WhenNoSshAgentIsConfigured_PassesBecauseItIsOptional()
    {
        var checks = await _service.RunAsync(CancellationToken.None);

        Assert.Equal(CheckStatus.Pass, checks.Single(check => check.Name == "SSH agent").Status);
    }

    [Fact]
    public async Task Run_WhenAToolFails_ReportsItAsFailed()
    {
        _processes.ExitCode = 1;

        var checks = await _service.RunAsync(CancellationToken.None);

        Assert.Equal(CheckStatus.Fail, checks.Single(check => check.Name == "git").Status);
    }

    private static SystemCheck SamePath(IReadOnlyList<SystemCheck> checks)
    {
        return checks.Single(check => check.Name.StartsWith("Data directory", StringComparison.Ordinal));
    }
}
