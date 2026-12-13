using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;

namespace DevHangar.Core.Git;

public sealed class GitAuthProvider(ICredentialStore credentials, ISecretProtector protector) : IGitAuthProvider
{
    public async Task<GitAuth?> GetAuthAsync(Workspace workspace, CancellationToken cancellationToken)
    {
        if (workspace.CredentialId is null)
        {
            return null;
        }

        var credential = await credentials.FindAsync(workspace.CredentialId.Value, cancellationToken);

        if (credential is null || credential.Kind != CredentialKind.Token || credential.EncryptedSecret is null)
        {
            return null;
        }

        var token = protector.Unprotect(credential.EncryptedSecret);

        return new GitAuth(credential.Username ?? "git", token);
    }
}
