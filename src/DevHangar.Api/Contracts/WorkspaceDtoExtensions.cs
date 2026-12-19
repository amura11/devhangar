using DevHangar.Core.Workspaces;

namespace DevHangar.Api.Contracts;

public static class WorkspaceDtoExtensions
{
    public static WorkspaceDto ToDto(this WorkspaceView view)
    {
        var workspace = view.Workspace;

        return new WorkspaceDto(
            workspace.Id,
            workspace.Slug,
            workspace.DisplayName,
            workspace.RepoUrl,
            workspace.Branch,
            workspace.RepoFolder,
            workspace.Status,
            workspace.CredentialId,
            workspace.AutoStart,
            workspace.IdleStopMinutes,
            workspace.GitUserName,
            workspace.GitUserEmail,
            workspace.ConfigSource,
            workspace.MaterializeDetached,
            workspace.TemplateId,
            view.RepoHasConfig,
            workspace.StatusMessage,
            workspace.ContainerName,
            workspace.CreatedAt,
            workspace.LastStartedAt,
            workspace.LastOperationId);
    }
}
