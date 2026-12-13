using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;
using Microsoft.AspNetCore.SignalR;

namespace DevHangar.Api.Hubs;

public sealed class SignalROperationEvents(IHubContext<EventsHub> hub) : IOperationEvents
{
    public Task WorkspaceStatusChangedAsync(Guid workspaceId, string status, string? message)
    {
        return hub.Clients.All.SendAsync("WorkspaceStatusChanged", workspaceId, status, message);
    }

    public Task WorkspaceDeletedAsync(Guid workspaceId)
    {
        return hub.Clients.All.SendAsync("WorkspaceDeleted", workspaceId);
    }

    public Task OperationLogAsync(Guid operationId, LogLine line)
    {
        var group = hub.Clients.Group(EventsHub.GroupName(operationId));
        var stream = line.Channel == LogChannel.Stderr ? "stderr" : "stdout";

        return group.SendAsync("OperationLog", operationId, line.Text, stream);
    }

    public Task WorkspaceStatsAsync(Guid workspaceId, ContainerUsage usage)
    {
        var group = hub.Clients.Group(EventsHub.StatsGroupName(workspaceId));

        return group.SendAsync("Stats", workspaceId, usage.CpuPercent, usage.MemoryBytes, usage.MemoryLimitBytes);
    }

    public Task OperationFinishedAsync(Guid operationId, OperationState state)
    {
        return hub.Clients.All.SendAsync("OperationFinished", operationId, state.ToString());
    }
}
