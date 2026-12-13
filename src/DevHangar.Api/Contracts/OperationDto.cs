using DevHangar.Core.Domain;

namespace DevHangar.Api.Contracts;

public record OperationDto(
    Guid Id,
    Guid WorkspaceId,
    OperationKind Kind,
    OperationState State,
    DateTimeOffset QueuedAt,
    DateTimeOffset? StartedAt,
    DateTimeOffset? FinishedAt,
    string? Summary);
