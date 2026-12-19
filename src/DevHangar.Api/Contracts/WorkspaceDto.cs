using DevHangar.Core.Domain;

namespace DevHangar.Api.Contracts;

public record WorkspaceDto(
    Guid Id,
    string Slug,
    string DisplayName,
    string RepoUrl,
    string? Branch,
    string RepoFolder,
    WorkspaceStatus Status,
    Guid? CredentialId,
    bool AutoStart,
    int? IdleStopMinutes,
    string? GitUserName,
    string? GitUserEmail,
    ConfigSource ConfigSource,
    bool MaterializeDetached,
    Guid? TemplateId,
    bool RepoHasConfig,
    string? StatusMessage,
    string? ContainerName,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastStartedAt,
    Guid? LastOperationId);
