using DevHangar.Core.Domain;

namespace DevHangar.Core.Credentials;

public interface ICredentialService
{
    Task<IReadOnlyList<GitCredential>> ListAsync(CancellationToken cancellationToken);

    Task<GitCredential> CreateAsync(CreateCredentialCommand command, CancellationToken cancellationToken);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}
