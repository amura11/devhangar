using DevHangar.Core.Workspaces;
using Microsoft.AspNetCore.SignalR;

namespace DevHangar.Api.Hubs;

/// <summary>
/// The browser terminal (xterm.js). One shell per connection. Output is pushed to the client as "Output".
/// </summary>
public class TerminalHub(IWorkspaceRuntimeService runtime, TerminalSessions sessions) : Hub
{
    public async Task Open(string workspace, int columns, int rows)
    {
        await sessions.CloseAsync(Context.ConnectionId);

        var session = await runtime.OpenTerminalAsync(workspace, columns, rows, Context.ConnectionAborted);

        sessions.Start(Context.ConnectionId, session);
    }

    public Task Input(string data)
    {
        return sessions.WriteAsync(Context.ConnectionId, data);
    }

    public Task Resize(int columns, int rows)
    {
        return sessions.ResizeAsync(Context.ConnectionId, columns, rows);
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await sessions.CloseAsync(Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }
}
