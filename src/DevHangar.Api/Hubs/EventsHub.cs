using Microsoft.AspNetCore.SignalR;

namespace DevHangar.Api.Hubs;

/// <summary>
/// Events flow server to client only. A client joins an operation's group to receive its log lines.
/// </summary>
public class EventsHub : Hub
{
    public Task SubscribeOperation(Guid operationId)
    {
        return Groups.AddToGroupAsync(Context.ConnectionId, GroupName(operationId));
    }

    public Task UnsubscribeOperation(Guid operationId)
    {
        return Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(operationId));
    }

    public static string GroupName(Guid operationId)
    {
        return $"operation:{operationId}";
    }
}
