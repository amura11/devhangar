using DevHangar.Core.Domain;

namespace DevHangar.Core.Credentials;

/// <param name="Token">The token, for a Token credential.</param>
/// <param name="PrivateKey">For an SshKey credential: a private key to import, or empty to generate a new key.</param>
public record CreateCredentialCommand(
    string Label,
    string Host,
    string? Username,
    string Token,
    CredentialKind Kind = CredentialKind.Token,
    string? PrivateKey = null);
