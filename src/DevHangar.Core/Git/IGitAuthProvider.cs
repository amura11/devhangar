using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;

namespace DevHangar.Core.Git;

public interface IGitAuthProvider
{
    /// <summary>
    /// The decrypted token or SSH key credential for a workspace, or null when it uses the SSH agent or no credential.
    /// </summary>
    Task<GitAuth?> GetAuthAsync(Workspace workspace, CancellationToken cancellationToken);

    Task<GitAuth?> GetAuthAsync(Guid? credentialId, CancellationToken cancellationToken);
}
