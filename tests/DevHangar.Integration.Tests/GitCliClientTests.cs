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

        await client.CloneAsync(source, null, destination, new CollectingLogSink(), CancellationToken.None);

        Assert.True(File.Exists(Path.Combine(destination, "README.md")));
    }

    [Fact]
    public async Task Clone_FromMissingRepository_ThrowsDevHangarException()
    {
        var destination = Path.Combine(_root, "clone");
        var client = new GitCliClient(new ProcessRunner(), new DevHangarOptions { DataDir = _root });

        await Assert.ThrowsAsync<DevHangarException>(
            () => client.CloneAsync(Path.Combine(_root, "missing"), null, destination, new CollectingLogSink(), CancellationToken.None));
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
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
