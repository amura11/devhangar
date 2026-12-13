using DevHangar.Core;
using DevHangar.Core.Infrastructure;

namespace DevHangar.Integration.Tests;

public sealed class GitConfigStoreTests : IDisposable
{
    private const string Directory1 = "workspaces/demo";

    private readonly string _root = Path.Combine(Path.GetTempPath(), $"devhangar-store-{Guid.NewGuid():N}");
    private readonly GitConfigStore _store;

    public GitConfigStoreTests()
    {
        _store = new GitConfigStore(new ProcessRunner(), new DevHangarOptions { DataDir = _root });
    }

    [Fact]
    public async Task Save_CommitsEachChangeWithTheFixedAuthor()
    {
        await _store.InitializeAsync(CancellationToken.None);

        await _store.SaveAsync(Directory1, "{ \"image\": \"a\" }", "workspace(demo): create", CancellationToken.None);
        await _store.SaveAsync(Directory1, "{ \"image\": \"b\" }", "workspace(demo): update", CancellationToken.None);

        var history = await _store.GetHistoryAsync(Directory1, CancellationToken.None);
        Assert.Equal(["workspace(demo): update", "workspace(demo): create"], history.Select(commit => commit.Message));
        Assert.Equal("DevHangar", await RunGitAsync("log", "-1", "--format=%an"));
    }

    [Fact]
    public async Task Save_WithUnchangedContent_DoesNotCreateACommit()
    {
        await _store.InitializeAsync(CancellationToken.None);
        await _store.SaveAsync(Directory1, "{}", "first", CancellationToken.None);

        var committed = await _store.SaveAsync(Directory1, "{}", "again", CancellationToken.None);

        Assert.False(committed);
        Assert.Single(await _store.GetHistoryAsync(Directory1, CancellationToken.None));
    }

    [Fact]
    public async Task Restore_ReturnsEarlierContentAsANewCommit()
    {
        await _store.InitializeAsync(CancellationToken.None);
        await _store.SaveAsync(Directory1, "{ \"image\": \"a\" }", "create", CancellationToken.None);
        await _store.SaveAsync(Directory1, "{ \"image\": \"b\" }", "update", CancellationToken.None);
        var history = await _store.GetHistoryAsync(Directory1, CancellationToken.None);
        var firstSha = history[^1].Sha;

        await _store.RestoreAsync(Directory1, firstSha, "restore", CancellationToken.None);

        var content = await _store.ReadAsync(Directory1, CancellationToken.None);
        Assert.Contains("\"a\"", content, StringComparison.Ordinal);
        Assert.Equal(3, (await _store.GetHistoryAsync(Directory1, CancellationToken.None)).Count);
    }

    [Fact]
    public async Task GetVersion_ReturnsTheFileAndTheDiffOfThatCommit()
    {
        await _store.InitializeAsync(CancellationToken.None);
        await _store.SaveAsync(Directory1, "{ \"image\": \"a\" }", "create", CancellationToken.None);
        await _store.SaveAsync(Directory1, "{ \"image\": \"b\" }", "update", CancellationToken.None);
        var history = await _store.GetHistoryAsync(Directory1, CancellationToken.None);

        var version = await _store.GetVersionAsync(Directory1, history[0].Sha, CancellationToken.None);

        Assert.Contains("\"b\"", version.Content, StringComparison.Ordinal);
        Assert.Contains("-{ \"image\": \"a\" }", version.Diff, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Delete_RemovesTheDirectoryButKeepsItsHistoryRecoverable()
    {
        await _store.InitializeAsync(CancellationToken.None);
        await _store.SaveAsync(Directory1, "{}", "create", CancellationToken.None);

        await _store.DeleteAsync(Directory1, "delete", CancellationToken.None);

        Assert.Null(await _store.ReadAsync(Directory1, CancellationToken.None));
        Assert.Equal(2, (await _store.GetHistoryAsync(Directory1, CancellationToken.None)).Count);
    }

    [Fact]
    public async Task Delete_WhenTheDirectoryNeverExisted_DoesNothing()
    {
        await _store.InitializeAsync(CancellationToken.None);

        await _store.DeleteAsync("workspaces/never-saved", "delete", CancellationToken.None);

        Assert.Null(await _store.ReadAsync("workspaces/never-saved", CancellationToken.None));
    }

    [Fact]
    public async Task Copy_DuplicatesAWholeDirectoryIncludingExtraFiles()
    {
        await _store.InitializeAsync(CancellationToken.None);
        await _store.SaveAsync("templates/node", "{ \"build\": { \"dockerfile\": \"Dockerfile\" } }", "create", CancellationToken.None);
        await File.WriteAllTextAsync(Path.Combine(_store.GetDirectoryPath("templates/node"), "Dockerfile"), "FROM alpine");

        await _store.CopyAsync("templates/node", Directory1, "copy", CancellationToken.None);

        Assert.True(File.Exists(Path.Combine(_store.GetDirectoryPath(Directory1), "Dockerfile")));
    }

    [Fact]
    public async Task GetDirectoryPath_WithTraversal_Throws()
    {
        await _store.InitializeAsync(CancellationToken.None);

        Assert.Throws<DevHangarException>(() => _store.GetDirectoryPath("../outside"));
    }

    [Fact]
    public async Task GetVersion_WithNonHexSha_ThrowsInsteadOfPassingItToGit()
    {
        await _store.InitializeAsync(CancellationToken.None);

        await Assert.ThrowsAsync<DevHangarException>(() => _store.GetVersionAsync(Directory1, "--output=x", CancellationToken.None));
    }

    public void Dispose()
    {
        _store.Dispose();

        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private async Task<string> RunGitAsync(params string[] arguments)
    {
        var configRoot = Path.Combine(_root, "configs");
        var request = new DevHangar.Core.Abstractions.ProcessRequest("git", ["-C", configRoot, .. arguments]);
        var result = await new ProcessRunner().RunAsync(request, new CollectingLogSink(), CancellationToken.None);

        return result.Stdout.Trim();
    }
}
