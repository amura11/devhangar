namespace DevHangar.Api.Contracts;

public record CreateWorkspaceResponse(WorkspaceDto Workspace, Guid OperationId);
