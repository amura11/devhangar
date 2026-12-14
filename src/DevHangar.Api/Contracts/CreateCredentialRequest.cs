using DevHangar.Core.Domain;

namespace DevHangar.Api.Contracts;

/// <param name="Kind">Token (the default) or SshKey.</param>
/// <param name="Token">The token, for a Token credential.</param>
/// <param name="PrivateKey">For an SshKey credential: a key to import. Leave empty to generate one.</param>
public record CreateCredentialRequest(
    string Label,
    string Host,
    string? Username,
    string? Token,
    CredentialKind? Kind = null,
    string? PrivateKey = null);
