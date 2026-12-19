namespace DevHangar.Api.Contracts;

public record CreateWorkspaceRequest(string RepoUrl, string? Branch, string? Name, Guid? TemplateId, Guid? CredentialId, string? RepoFolder);
