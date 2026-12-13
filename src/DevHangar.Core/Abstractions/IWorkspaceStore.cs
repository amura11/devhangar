using DevHangar.Core.Domain;

namespace DevHangar.Core.Abstractions;

public interface IWorkspaceStore
{
    Task<IReadOnlyList<Workspace>> ListAsync(CancellationToken cancellationToken);

    Task<Workspace?> FindByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<Workspace?> FindByIdOrSlugAsync(string idOrSlug, CancellationToken cancellationToken);

    Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken);

    Task<bool> AnyUsingCredentialAsync(Guid credentialId, CancellationToken cancellationToken);

    void Add(Workspace workspace);

    void Remove(Workspace workspace);

    Task SaveAsync(CancellationToken cancellationToken);
}
