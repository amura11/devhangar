using DevHangar.Core.Domain;

namespace DevHangar.Api.Contracts;

/// <summary>
/// A stored credential as the UI sees it. The token is never included (design §12).
/// </summary>
public record CredentialDto(Guid Id, string Label, CredentialKind Kind, string Host, string? Username, DateTimeOffset CreatedAt);
