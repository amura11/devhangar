namespace DevHangar.Core.Abstractions;

/// <summary>
/// The Config Store: a local git repository holding every Detached Config and Template, so each has a history
/// (design §6.5). Every write is a commit. Directories are relative to the store root, see <see cref="ConfigPaths"/>.
/// </summary>
public interface IConfigStore
{
    Task InitializeAsync(CancellationToken cancellationToken);

    /// <summary>
    /// The absolute path of a directory, for passing to the devcontainer CLI.
    /// </summary>
    string GetDirectoryPath(string directory);

    Task<string?> ReadAsync(string directory, CancellationToken cancellationToken);

    /// <summary>
    /// Writes devcontainer.json and commits it. Returns false when the content did not change.
    /// </summary>
    Task<bool> SaveAsync(string directory, string content, string message, CancellationToken cancellationToken);

    /// <summary>
    /// Copies a whole config directory (devcontainer.json and any Dockerfile beside it) and commits it.
    /// </summary>
    Task CopyAsync(string fromDirectory, string toDirectory, string message, CancellationToken cancellationToken);

    Task DeleteAsync(string directory, string message, CancellationToken cancellationToken);

    Task<IReadOnlyList<ConfigCommit>> GetHistoryAsync(string directory, CancellationToken cancellationToken);

    Task<ConfigVersion> GetVersionAsync(string directory, string sha, CancellationToken cancellationToken);

    /// <summary>
    /// Restores a directory to an earlier version as a new commit, so history is never rewritten.
    /// </summary>
    Task RestoreAsync(string directory, string sha, string message, CancellationToken cancellationToken);
}
