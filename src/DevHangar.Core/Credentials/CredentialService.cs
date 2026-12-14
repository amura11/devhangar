using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;

namespace DevHangar.Core.Credentials;

public sealed class CredentialService(
    ICredentialStore credentials,
    IWorkspaceStore workspaces,
    ISecretProtector protector,
    ISshKeyTool sshKeys,
    TimeProvider timeProvider) : ICredentialService
{
    public Task<IReadOnlyList<GitCredential>> ListAsync(CancellationToken cancellationToken)
    {
        return credentials.ListAsync(cancellationToken);
    }

    public async Task<GitCredential> CreateAsync(CreateCredentialCommand command, CancellationToken cancellationToken)
    {
        var host = command.Host?.Trim().ToLowerInvariant() ?? "";

        if (host.Length == 0 || host.Any(char.IsWhiteSpace) || host.Contains('/', StringComparison.Ordinal))
        {
            throw DevHangarException.Invalid("Enter a host name such as github.com.");
        }

        var credential = new GitCredential
        {
            Label = string.IsNullOrWhiteSpace(command.Label) ? host : command.Label.Trim(),
            Kind = command.Kind,
            Host = host,
            Username = string.IsNullOrWhiteSpace(command.Username) ? null : command.Username.Trim(),
            CreatedAt = timeProvider.GetUtcNow(),
        };

        if (command.Kind == CredentialKind.SshKey)
        {
            await FillSshKeyAsync(credential, command.PrivateKey, cancellationToken);
        }
        else if (command.Kind == CredentialKind.Token)
        {
            FillToken(credential, command.Token);
        }
        else
        {
            throw DevHangarException.Invalid("Choose a token or an SSH key.");
        }

        credentials.Add(credential);
        await credentials.SaveAsync(cancellationToken);

        return credential;
    }

    private void FillToken(GitCredential credential, string? token)
    {
        var trimmed = token?.Trim() ?? "";

        if (trimmed.Length == 0)
        {
            throw DevHangarException.Invalid("A token is required.");
        }

        credential.EncryptedSecret = protector.Protect(trimmed);
    }

    private async Task FillSshKeyAsync(GitCredential credential, string? importedKey, CancellationToken cancellationToken)
    {
        string privateKey;
        string publicKey;

        if (string.IsNullOrWhiteSpace(importedKey))
        {
            var pair = await sshKeys.GenerateAsync($"devhangar:{credential.Label}", cancellationToken);
            privateKey = pair.PrivateKey;
            publicKey = pair.PublicKey;
        }
        else
        {
            privateKey = importedKey.Trim();
            publicKey = await sshKeys.DerivePublicKeyAsync(privateKey, cancellationToken);
        }

        credential.EncryptedSecret = protector.Protect(privateKey);
        credential.PublicKey = publicKey;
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
