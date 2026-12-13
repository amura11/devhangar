using DevHangar.Core.Domain;

namespace DevHangar.Api.Contracts;

public record SetConfigSourceRequest(ConfigSource Source, Guid? TemplateId, bool CopyFromRepo, string? Content);
