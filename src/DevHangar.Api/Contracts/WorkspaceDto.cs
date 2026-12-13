using DevHangar.Core.Domain;

namespace DevHangar.Api.Contracts;

public record WorkspaceDto(
    Guid Id,
    string Slug,
    string DisplayName,
    string RepoUrl,
    string? Branch,
    WorkspaceStatus Status,
    string? StatusMessage,
    string? ContainerName,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastStartedAt,
    Guid? LastOperationId);
