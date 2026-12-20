using DevHangar.Core.Abstractions;
using DevHangar.Core.Infrastructure;
using DevHangar.Core.Tests.Fakes;

namespace DevHangar.Core.Tests.Infrastructure;

public sealed class GitCliClientFailureTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"devhangar-test-{Guid.NewGuid():N}");

    [Fact]
    public async Task Clone_WhenServerAsksForALogin_AddsACredentialHintToTheError()
    {
        var runner = new FakeProcessRunner
        {
            ExitCode = 128,
            LogLines = ["fatal: could not read Username for 'https://git.example.com': terminal prompts disabled"],
        };
        var client = new GitCliClient(runner, new DevHangarOptions { DataDir = _root });

        var exception = await Assert.ThrowsAsync<DevHangarException>(
            () => client.CloneAsync("https://git.example.com/owner/repo", null, Path.Combine(_root, "clone"), null, new StringLogSink(), CancellationToken.None));

        Assert.StartsWith("git clone failed (exit code 128).", exception.Message, StringComparison.Ordinal);
        Assert.Contains("token credential", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Clone_WhenFailingForAnotherReason_KeepsThePlainError()
    {
        var runner = new FakeProcessRunner
        {
            ExitCode = 128,
            LogLines = ["fatal: repository '/srv/missing' does not exist"],
        };
        var client = new GitCliClient(runner, new DevHangarOptions { DataDir = _root });

        var exception = await Assert.ThrowsAsync<DevHangarException>(
            () => client.CloneAsync("/srv/missing", null, Path.Combine(_root, "clone"), null, new StringLogSink(), CancellationToken.None));

        Assert.Equal("git clone failed (exit code 128).", exception.Message);
    }

    [Fact]
    public async Task Clone_PassesGitOutputThroughToTheLog()
    {
        var runner = new FakeProcessRunner
        {
            LogLines = ["Cloning into 'clone'..."],
        };
        var client = new GitCliClient(runner, new DevHangarOptions { DataDir = _root });
        var log = new StringLogSink();

        await client.CloneAsync("https://git.example.com/owner/repo", null, Path.Combine(_root, "clone"), null, log, CancellationToken.None);

        Assert.Equal("Cloning into 'clone'...", log.ToString());
    }

    [Fact]
    public async Task GetStatus_RunsEveryGitCommandWithoutOptionalLocks()
    {
        var runner = new FakeProcessRunner { Output = "# branch.head main\n" };
        var client = new GitCliClient(runner, new DevHangarOptions { DataDir = _root });

        await client.GetStatusAsync(_root, CancellationToken.None);

        Assert.NotEmpty(runner.Requests);
        Assert.All(runner.Requests, StartsWithNoOptionalLocks);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private static void StartsWithNoOptionalLocks(ProcessRequest request)
    {
        Assert.Equal("--no-optional-locks", request.Arguments[0]);
    }
}
