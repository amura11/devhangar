namespace DevHangar.Core.Workspaces;

public record CreateWorkspaceCommand(
    string RepoUrl,
    string? Branch,
    string? Name,
    Guid? TemplateId = null,
    Guid? CredentialId = null,
    string? RepoFolder = null);
