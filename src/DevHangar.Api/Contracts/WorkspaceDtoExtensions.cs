using DevHangar.Core.Domain;

namespace DevHangar.Api.Contracts;

public static class WorkspaceDtoExtensions
{
    public static WorkspaceDto ToDto(this Workspace workspace)
    {
        return new WorkspaceDto(
            workspace.Id,
            workspace.Slug,
            workspace.DisplayName,
            workspace.RepoUrl,
            workspace.Branch,
            workspace.Status,
            workspace.StatusMessage,
            workspace.ContainerName,
            workspace.CreatedAt,
            workspace.LastStartedAt,
            workspace.LastOperationId);
    }
}
