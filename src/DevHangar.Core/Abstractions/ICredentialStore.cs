using DevHangar.Core.Domain;

namespace DevHangar.Core.Abstractions;

public interface ICredentialStore
{
    Task<IReadOnlyList<GitCredential>> ListAsync(CancellationToken cancellationToken);

    Task<GitCredential?> FindAsync(Guid id, CancellationToken cancellationToken);

    void Add(GitCredential credential);

    void Remove(GitCredential credential);

    Task SaveAsync(CancellationToken cancellationToken);
}
