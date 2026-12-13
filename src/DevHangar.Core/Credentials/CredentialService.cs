using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;

namespace DevHangar.Core.Credentials;

public sealed class CredentialService(
    ICredentialStore credentials,
    IWorkspaceStore workspaces,
    ISecretProtector protector,
    TimeProvider timeProvider) : ICredentialService
{
    public Task<IReadOnlyList<GitCredential>> ListAsync(CancellationToken cancellationToken)
    {
        return credentials.ListAsync(cancellationToken);
    }

    public async Task<GitCredential> CreateAsync(CreateCredentialCommand command, CancellationToken cancellationToken)
    {
        var host = command.Host?.Trim().ToLowerInvariant() ?? "";
        var token = command.Token?.Trim() ?? "";

        if (host.Length == 0 || host.Any(char.IsWhiteSpace) || host.Contains('/', StringComparison.Ordinal))
        {
            throw DevHangarException.Invalid("Enter a host name such as github.com.");
        }

        if (token.Length == 0)
        {
            throw DevHangarException.Invalid("A token is required.");
        }

        var label = string.IsNullOrWhiteSpace(command.Label) ? host : command.Label.Trim();
        var username = string.IsNullOrWhiteSpace(command.Username) ? null : command.Username.Trim();

        var credential = new GitCredential
        {
            Label = label,
            Kind = CredentialKind.Token,
            Host = host,
            Username = username,
            EncryptedSecret = protector.Protect(token),
            CreatedAt = timeProvider.GetUtcNow(),
        };

        credentials.Add(credential);
        await credentials.SaveAsync(cancellationToken);

        return credential;
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var credential = await credentials.FindAsync(id, cancellationToken);

        if (credential is null)
        {
            throw DevHangarException.NotFound("Credential not found.");
        }

        if (await workspaces.AnyUsingCredentialAsync(id, cancellationToken))
        {
            throw DevHangarException.Conflict("A workspace still uses this credential.");
        }

        credentials.Remove(credential);
        await credentials.SaveAsync(cancellationToken);
    }
}
