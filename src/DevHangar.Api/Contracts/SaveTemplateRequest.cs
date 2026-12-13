namespace DevHangar.Api.Contracts;

/// <summary>
/// For create, give <see cref="Content"/> or <see cref="FromWorkspace"/>. For update, content is optional.
/// </summary>
public record SaveTemplateRequest(string Name, string? Description, string? Content, string? FromWorkspace);
