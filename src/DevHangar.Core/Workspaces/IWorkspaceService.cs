using DevHangar.Core.Domain;

namespace DevHangar.Core.Workspaces;

public interface IWorkspaceService
{
    Task<IReadOnlyList<WorkspaceView>> ListAsync(CancellationToken cancellationToken);

    Task<WorkspaceView> GetAsync(string idOrSlug, CancellationToken cancellationToken);

    Task<CreatedWorkspace> CreateAsync(CreateWorkspaceCommand command, CancellationToken cancellationToken);

    /// <summary>
    /// Queues the action and returns the operation to follow (the last one, for a restart).
    /// </summary>
    Task<Operation> QueueActionAsync(string idOrSlug, WorkspaceAction action, CancellationToken cancellationToken, string? reason = null);

    Task<Operation> QueueDeleteAsync(string idOrSlug, bool keepFiles, CancellationToken cancellationToken);

    Task<Workspace> UpdateOptionsAsync(string idOrSlug, UpdateWorkspaceOptionsCommand command, CancellationToken cancellationToken);

    /// <summary>
    /// Creates a new workspace from an existing one: same repo, branch, credential, options and Detached Config,
    /// with a fresh clone (design §M4).
    /// </summary>
    /// <summary>
    /// Queues moving the clone to another folder. The container is removed and, if it was running, brought up again.
    /// </summary>
    Task<Operation> QueueRenameRepoFolderAsync(string idOrSlug, string newRepoFolder, CancellationToken cancellationToken);

    Task<CreatedWorkspace> DuplicateAsync(string idOrSlug, string? newName, string? repoFolder, CancellationToken cancellationToken);

    Task<ConnectInfo> GetConnectInfoAsync(string idOrSlug, CancellationToken cancellationToken);
}
