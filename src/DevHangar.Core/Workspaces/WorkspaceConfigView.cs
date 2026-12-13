using DevHangar.Core.Domain;

namespace DevHangar.Core.Workspaces;

public record WorkspaceConfigView(
    ConfigSource Source,
    string? DetachedContent,
    string? RepoContent,
    bool MaterializeDetached,
    Guid? TemplateId);
