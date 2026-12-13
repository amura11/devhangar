using DevHangar.Core.Stats;
using Microsoft.AspNetCore.SignalR;

namespace DevHangar.Api.Hubs;

/// <summary>
/// Events flow server to client only. A client joins an operation's group to receive its log lines,
/// and a workspace's stats group to receive CPU and memory ticks while it is watching.
/// </summary>
public class EventsHub(IStatsSubscriptions statsSubscriptions) : Hub
{
    public Task SubscribeOperation(Guid operationId)
    {
        return Groups.AddToGroupAsync(Context.ConnectionId, GroupName(operationId));
    }

    public Task UnsubscribeOperation(Guid operationId)
    {
        return Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(operationId));
    }

    public Task SubscribeStats(Guid workspaceId)
    {
        statsSubscriptions.Subscribe(Context.ConnectionId, workspaceId);

        return Groups.AddToGroupAsync(Context.ConnectionId, StatsGroupName(workspaceId));
    }

    public Task UnsubscribeStats(Guid workspaceId)
    {
        statsSubscriptions.Unsubscribe(Context.ConnectionId, workspaceId);

        return Groups.RemoveFromGroupAsync(Context.ConnectionId, StatsGroupName(workspaceId));
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        statsSubscriptions.RemoveConnection(Context.ConnectionId);

        return base.OnDisconnectedAsync(exception);
    }

    public static string GroupName(Guid operationId)
    {
        return $"operation:{operationId}";
    }

    public static string StatsGroupName(Guid workspaceId)
    {
        return $"stats:{workspaceId}";
    }
}
