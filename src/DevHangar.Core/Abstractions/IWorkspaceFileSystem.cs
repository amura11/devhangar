using DevHangar.Core.Domain;

namespace DevHangar.Core.Abstractions;

/// <summary>
/// The on-disk layout of workspaces (design §5.3).
/// </summary>
public interface IWorkspaceFileSystem
{
    string GetRepoDirectory(Workspace workspace);

    bool IsCloned(Workspace workspace);

    /// <summary>
    /// Makes sure the workspace directory exists and that no half-finished clone is in the way.
    /// </summary>
    void PrepareForClone(Workspace workspace);

    /// <summary>
    /// Moves the clone to another folder in the same workspace directory. Does nothing when there is no clone yet.
    /// </summary>
    void MoveRepoFolder(Workspace workspace, string newRepoFolder);

    void DeleteWorkspace(string slug);

    /// <summary>
    /// Copies a config directory into the repo's .devcontainer folder and adds it to .git/info/exclude,
    /// a local-only ignore that is never committed (design §6.2).
    /// </summary>
    void MaterializeConfig(Workspace workspace, string sourceDirectory);

    string GetOperationLogPath(string slug, Guid operationId, DateTimeOffset queuedAt, string kind);

    ILogWriter OpenLog(string logPath);

    string ReadLog(string logPath);
}
