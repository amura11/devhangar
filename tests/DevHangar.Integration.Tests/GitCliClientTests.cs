using DevHangar.Core;
using DevHangar.Core.Infrastructure;

namespace DevHangar.Integration.Tests;

public sealed class GitCliClientTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"devhangar-test-{Guid.NewGuid():N}");

    [Fact]
    public async Task Clone_FromLocalRepository_CopiesTheWorkingTree()
    {
        var source = await CreateSourceRepositoryAsync();
        var destination = Path.Combine(_root, "clone");
        var client = new GitCliClient(new ProcessRunner(), new DevHangarOptions { DataDir = _root });

        await client.CloneAsync(source, null, destination, null, new CollectingLogSink(), CancellationToken.None);

        Assert.True(File.Exists(Path.Combine(destination, "README.md")));
    }

    [Fact]
    public async Task Clone_FromMissingRepository_ThrowsDevHangarException()
    {
        var destination = Path.Combine(_root, "clone");
        var client = new GitCliClient(new ProcessRunner(), new DevHangarOptions { DataDir = _root });

        await Assert.ThrowsAsync<DevHangarException>(
            () => client.CloneAsync(Path.Combine(_root, "missing"), null, destination, null, new CollectingLogSink(), CancellationToken.None));
    }

    [Fact]
    public async Task GetStatus_ReportsDirtyAheadAndBehindAgainstTheUpstream()
    {
        var source = await CreateSourceRepositoryAsync();
        var destination = Path.Combine(_root, "clone");
        var client = new GitCliClient(new ProcessRunner(), new DevHangarOptions { DataDir = _root });
        await client.CloneAsync(source, null, destination, null, new CollectingLogSink(), CancellationToken.None);

        await File.WriteAllTextAsync(Path.Combine(destination, "local.txt"), "untracked");
        await RunGitAsync(source, "-c", "user.name=t", "-c", "user.email=t@e", "commit", "--allow-empty", "-q", "-m", "upstream change");
        await client.FetchAsync(destination, null, new CollectingLogSink(), CancellationToken.None);

        var status = await client.GetStatusAsync(destination, CancellationToken.None);

        Assert.Equal("main", status.Branch);
        Assert.True(status.IsDirty);
        Assert.True(status.HasUpstream);
        Assert.Equal(1, status.Behind);
        Assert.Equal(0, status.Ahead);
    }

    [Fact]
    public async Task GetStatus_ReportsTheLastCommitAndChangedFileCount()
    {
        var source = await CreateSourceRepositoryAsync();
        var destination = Path.Combine(_root, "clone");
        var client = new GitCliClient(new ProcessRunner(), new DevHangarOptions { DataDir = _root });
        await client.CloneAsync(source, null, destination, null, new CollectingLogSink(), CancellationToken.None);
        await File.WriteAllTextAsync(Path.Combine(destination, "README.md"), "changed");
        await File.WriteAllTextAsync(Path.Combine(destination, "local.txt"), "untracked");

        var status = await client.GetStatusAsync(destination, CancellationToken.None);

        Assert.Equal(2, status.ChangedFileCount);
        Assert.NotNull(status.LastCommit);
        Assert.Equal("initial", status.LastCommit.Subject);
        Assert.Equal(40, status.LastCommit.Sha.Length);
    }

    [Fact]
    public async Task GetStatus_OnARepositoryWithNoCommits_HasNoLastCommit()
    {
        var repository = Path.Combine(_root, "empty");
        Directory.CreateDirectory(repository);
        await RunGitAsync(repository, "init", "-q", "-b", "main");
        var client = new GitCliClient(new ProcessRunner(), new DevHangarOptions { DataDir = _root });

        var status = await client.GetStatusAsync(repository, CancellationToken.None);

        Assert.Equal("main", status.Branch);
        Assert.Null(status.LastCommit);
    }

    [Fact]
    public async Task PullFastForward_BringsInUpstreamCommits()
    {
        var source = await CreateSourceRepositoryAsync();
        var destination = Path.Combine(_root, "clone");
        var client = new GitCliClient(new ProcessRunner(), new DevHangarOptions { DataDir = _root });
        await client.CloneAsync(source, null, destination, null, new CollectingLogSink(), CancellationToken.None);
        await File.WriteAllTextAsync(Path.Combine(source, "new.txt"), "x");
        await RunGitAsync(source, "add", ".");
        await RunGitAsync(source, "-c", "user.name=t", "-c", "user.email=t@e", "commit", "-q", "-m", "more");

        await client.PullFastForwardAsync(destination, null, new CollectingLogSink(), CancellationToken.None);

        Assert.True(File.Exists(Path.Combine(destination, "new.txt")));
    }

    [Fact]
    public async Task PullFastForward_WhenHistoriesDiverged_FailsInsteadOfMerging()
    {
        var source = await CreateSourceRepositoryAsync();
        var destination = Path.Combine(_root, "clone");
        var client = new GitCliClient(new ProcessRunner(), new DevHangarOptions { DataDir = _root });
        await client.CloneAsync(source, null, destination, null, new CollectingLogSink(), CancellationToken.None);
        await RunGitAsync(source, "-c", "user.name=t", "-c", "user.email=t@e", "commit", "--allow-empty", "-q", "-m", "remote");
        await RunGitAsync(destination, "-c", "user.name=t", "-c", "user.email=t@e", "commit", "--allow-empty", "-q", "-m", "local");

        await Assert.ThrowsAsync<DevHangarException>(
            () => client.PullFastForwardAsync(destination, null, new CollectingLogSink(), CancellationToken.None));
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private static async Task RunGitAsync(string directory, params string[] arguments)
    {
        var request = new DevHangar.Core.Abstractions.ProcessRequest("git", arguments, directory);
        await new ProcessRunner().RunAsync(request, new CollectingLogSink(), CancellationToken.None);
    }

    private async Task<string> CreateSourceRepositoryAsync()
    {
        var source = Path.Combine(_root, "source");
        Directory.CreateDirectory(source);
        await File.WriteAllTextAsync(Path.Combine(source, "README.md"), "hello");

        var runner = new ProcessRunner();
        var sink = new CollectingLogSink();
        string[][] commands =
        [
            ["init", "-q", "-b", "main"],
            ["add", "."],
            ["-c", "user.name=test", "-c", "user.email=test@example.com", "commit", "-q", "-m", "initial"],
        ];

        foreach (var arguments in commands)
        {
            var request = new DevHangar.Core.Abstractions.ProcessRequest("git", arguments, source);
            await runner.RunAsync(request, sink, CancellationToken.None);
        }

        return source;
    }
}
