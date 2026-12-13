namespace DevHangar.Core.Abstractions;

/// <summary>
/// The on-disk layout of workspaces (design §5.3).
/// </summary>
public interface IWorkspaceFileSystem
{
    string GetRepoDirectory(string slug);

    bool IsCloned(string slug);

    /// <summary>
    /// Makes sure the workspace directory exists and that no half-finished clone is in the way.
    /// </summary>
    void PrepareForClone(string slug);

    void DeleteWorkspace(string slug);

    /// <summary>
    /// Copies a config directory into the repo's .devcontainer folder and adds it to .git/info/exclude,
    /// a local-only ignore that is never committed (design §6.2).
    /// </summary>
    void MaterializeConfig(string slug, string sourceDirectory);

    string GetOperationLogPath(string slug, Guid operationId, DateTimeOffset queuedAt, string kind);

    ILogWriter OpenLog(string logPath);

    string ReadLog(string logPath);
}
