namespace DevHangar.Core.Abstractions;

public interface IGitClient
{
    Task CloneAsync(
        string repoUrl,
        string? branch,
        string destinationDirectory,
        GitAuth? auth,
        ILogSink log,
        CancellationToken cancellationToken);

    Task FetchAsync(string repoDirectory, GitAuth? auth, ILogSink log, CancellationToken cancellationToken);

    /// <summary>
    /// Fetches and fast-forwards. Fails instead of merging when the branches have diverged.
    /// </summary>
    Task PullFastForwardAsync(string repoDirectory, GitAuth? auth, ILogSink log, CancellationToken cancellationToken);

    Task<GitStatus> GetStatusAsync(string repoDirectory, CancellationToken cancellationToken);
}
