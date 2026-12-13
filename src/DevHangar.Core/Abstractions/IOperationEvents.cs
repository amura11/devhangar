using DevHangar.Core.Domain;

namespace DevHangar.Core.Abstractions;

/// <summary>
/// Pushes live updates to connected clients (SignalR in the API).
/// </summary>
public interface IOperationEvents
{
    Task WorkspaceStatusChangedAsync(Guid workspaceId, string status, string? message);

    Task WorkspaceDeletedAsync(Guid workspaceId);

    Task OperationLogAsync(Guid operationId, LogLine line);

    Task WorkspaceStatsAsync(Guid workspaceId, ContainerUsage usage);

    Task OperationFinishedAsync(Guid operationId, OperationState state);
}
