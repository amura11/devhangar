using DevHangar.Core.Domain;

namespace DevHangar.Api.Contracts;

public record TemplateDto(
    Guid Id,
    string Slug,
    string Name,
    string Description,
    TemplateSource Source,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string? Content);
