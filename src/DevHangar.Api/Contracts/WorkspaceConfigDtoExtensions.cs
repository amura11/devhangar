using DevHangar.Core.Workspaces;

namespace DevHangar.Api.Contracts;

public static class WorkspaceConfigDtoExtensions
{
    public static WorkspaceConfigDto ToDto(this WorkspaceConfigView view)
    {
        return new WorkspaceConfigDto(
            view.Source,
            view.DetachedContent,
            view.RepoContent,
            view.MaterializeDetached,
            view.TemplateId);
    }
}
