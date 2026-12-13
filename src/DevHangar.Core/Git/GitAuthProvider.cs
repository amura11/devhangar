using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;

namespace DevHangar.Core.Git;

public sealed class GitAuthProvider(ICredentialStore credentials, ISecretProtector protector) : IGitAuthProvider
{
    public Task<GitAuth?> GetAuthAsync(Workspace workspace, CancellationToken cancellationToken)
    {
        return GetAuthAsync(workspace.CredentialId, cancellationToken);
    }

    public async Task<GitAuth?> GetAuthAsync(Guid? credentialId, CancellationToken cancellationToken)
    {
        if (credentialId is null)
        {
            return null;
        }

        var credential = await credentials.FindAsync(credentialId.Value, cancellationToken);

        if (credential is null || credential.Kind != CredentialKind.Token || credential.EncryptedSecret is null)
        {
            return null;
        }

        var token = protector.Unprotect(credential.EncryptedSecret);

        return new GitAuth(credential.Username ?? "git", token);
    }
}
