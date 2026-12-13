using System.Collections.ObjectModel;
using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Tests.Fakes;

public sealed class FakeConfigStore : IConfigStore
{
    public Dictionary<string, string> Files { get; } = [];

    public Collection<string> Commits { get; } = [];

    public Task InitializeAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public string GetDirectoryPath(string directory)
    {
        return $"/configs/{directory}";
    }

    public Task<string?> ReadAsync(string directory, CancellationToken cancellationToken)
    {
        Files.TryGetValue(directory, out var content);

        return Task.FromResult(content);
    }

    public Task<bool> SaveAsync(string directory, string content, string message, CancellationToken cancellationToken)
    {
        Files[directory] = content;
        Commits.Add(message);

        return Task.FromResult(true);
    }

    public Task CopyAsync(string fromDirectory, string toDirectory, string message, CancellationToken cancellationToken)
    {
        Files[toDirectory] = Files[fromDirectory];
        Commits.Add(message);

        return Task.CompletedTask;
    }

    public Task DeleteAsync(string directory, string message, CancellationToken cancellationToken)
    {
        Files.Remove(directory);
        Commits.Add(message);

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<ConfigCommit>> GetHistoryAsync(string directory, CancellationToken cancellationToken)
    {
        return Task.FromResult<IReadOnlyList<ConfigCommit>>([]);
    }

    public Task<ConfigVersion> GetVersionAsync(string directory, string sha, CancellationToken cancellationToken)
    {
        return Task.FromResult(new ConfigVersion(sha, "", ""));
    }

    public Task RestoreAsync(string directory, string sha, string message, CancellationToken cancellationToken)
    {
        Commits.Add(message);

        return Task.CompletedTask;
    }

    public Collection<string?> Remotes { get; } = [];

    public int PushCount { get; private set; }

    public Task ImportDirectoryAsync(string sourceDirectory, string toDirectory, string message, CancellationToken cancellationToken)
    {
        Files[toDirectory] = "{ \"imported\": true }";
        Commits.Add(message);

        return Task.CompletedTask;
    }

    public Task SetRemoteAsync(string? remoteUrl, CancellationToken cancellationToken)
    {
        Remotes.Add(remoteUrl);

        return Task.CompletedTask;
    }

    public Task<bool> PushAsync(GitAuth? auth, ILogSink log, CancellationToken cancellationToken)
    {
        PushCount++;

        return Task.FromResult(true);
    }
}
