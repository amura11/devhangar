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

    string GetOperationLogPath(string slug, Guid operationId, DateTimeOffset queuedAt, string kind);

    ILogWriter OpenLog(string logPath);

    string ReadLog(string logPath);
}
