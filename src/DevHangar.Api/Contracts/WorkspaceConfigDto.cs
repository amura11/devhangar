using DevHangar.Core.Domain;

namespace DevHangar.Api.Contracts;

public record WorkspaceConfigDto(
    ConfigSource Source,
    string? DetachedContent,
    string? RepoContent,
    bool MaterializeDetached,
    Guid? TemplateId);
