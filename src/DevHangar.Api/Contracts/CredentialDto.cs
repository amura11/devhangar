using DevHangar.Core.Domain;

namespace DevHangar.Api.Contracts;

/// <summary>
/// A stored credential as the UI sees it. A token or private key is never included (design §12); the public half
/// of an SSH key is, so it can be added to the git host.
/// </summary>
public record CredentialDto(Guid Id, string Label, CredentialKind Kind, string Host, string? Username, string? PublicKey, DateTimeOffset CreatedAt);
