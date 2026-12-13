using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Workspaces;

public interface IWorkspaceConfigService
{
    Task<WorkspaceConfigView> GetAsync(string idOrSlug, CancellationToken cancellationToken);

    /// <summary>
    /// Validates and saves the Detached Config as a new Config Store commit.
    /// </summary>
    Task SaveAsync(string idOrSlug, string content, CancellationToken cancellationToken);

    Task SetSourceAsync(string idOrSlug, SetConfigSourceCommand command, CancellationToken cancellationToken);

    Task SetMaterializeAsync(string idOrSlug, bool materialize, CancellationToken cancellationToken);

    Task<IReadOnlyList<ConfigCommit>> GetHistoryAsync(string idOrSlug, CancellationToken cancellationToken);

    Task<ConfigVersion> GetVersionAsync(string idOrSlug, string sha, CancellationToken cancellationToken);

    Task RestoreAsync(string idOrSlug, string sha, CancellationToken cancellationToken);
}
