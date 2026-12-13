using System.Collections.ObjectModel;
using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;

namespace DevHangar.Core.Tests.Fakes;

public sealed class FakeOperationEvents : IOperationEvents
{
    public Collection<string> Statuses { get; } = [];

    public Collection<Guid> DeletedWorkspaces { get; } = [];

    public Task WorkspaceStatusChangedAsync(Guid workspaceId, string status, string? message)
    {
        Statuses.Add(status);

        return Task.CompletedTask;
    }

    public Task WorkspaceDeletedAsync(Guid workspaceId)
    {
        DeletedWorkspaces.Add(workspaceId);

        return Task.CompletedTask;
    }

    public Task OperationLogAsync(Guid operationId, LogLine line)
    {
        return Task.CompletedTask;
    }

    public Task OperationFinishedAsync(Guid operationId, OperationState state)
    {
        return Task.CompletedTask;
    }

    public Collection<Guid> StatsPublished { get; } = [];

    public Task WorkspaceStatsAsync(Guid workspaceId, ContainerUsage usage)
    {
        StatsPublished.Add(workspaceId);

        return Task.CompletedTask;
    }
}
