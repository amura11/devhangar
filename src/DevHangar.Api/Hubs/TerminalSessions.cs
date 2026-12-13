using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using DevHangar.Core.Abstractions;
using Microsoft.AspNetCore.SignalR;

namespace DevHangar.Api.Hubs;

/// <summary>
/// One terminal per hub connection. Pumps the shell's output to the browser until the shell ends or the connection closes.
/// </summary>
public sealed class TerminalSessions(IHubContext<TerminalHub> hub)
{
    private const int BufferSize = 8192;

    private readonly ConcurrentDictionary<string, RunningTerminal> _sessions = new();

    [SuppressMessage("Reliability", "CA2000:Dispose objects before losing scope", Justification = "Ownership passes to the RunningTerminal, which CloseAsync disposes.")]
    public void Start(string connectionId, ITerminalSession session)
    {
        var cancellation = new CancellationTokenSource();
        var terminal = new RunningTerminal(session, cancellation);

        if (_sessions.TryAdd(connectionId, terminal))
        {
            _ = PumpAsync(connectionId, terminal);
        }
    }

    public async Task WriteAsync(string connectionId, string text)
    {
        if (_sessions.TryGetValue(connectionId, out var terminal))
        {
            await terminal.Session.WriteAsync(Encoding.UTF8.GetBytes(text), CancellationToken.None);
        }
    }

    public async Task ResizeAsync(string connectionId, int columns, int rows)
    {
        if (_sessions.TryGetValue(connectionId, out var terminal))
        {
            await terminal.Session.ResizeAsync(columns, rows, CancellationToken.None);
        }
    }

    public async Task CloseAsync(string connectionId)
    {
        if (_sessions.TryRemove(connectionId, out var terminal))
        {
            await terminal.Cancellation.CancelAsync();
            await terminal.Session.DisposeAsync();
            terminal.Cancellation.Dispose();
        }
    }

    private async Task PumpAsync(string connectionId, RunningTerminal terminal)
    {
        var buffer = new byte[BufferSize];
        var decoder = Encoding.UTF8.GetDecoder();
        var chars = new char[Encoding.UTF8.GetMaxCharCount(BufferSize)];

        try
        {
            while (!terminal.Cancellation.IsCancellationRequested)
            {
                var read = await terminal.Session.ReadAsync(buffer, terminal.Cancellation.Token);

                if (read == 0)
                {
                    break;
                }

                var count = decoder.GetChars(buffer, 0, read, chars, 0);
                await hub.Clients.Client(connectionId).SendAsync("Output", new string(chars, 0, count));
            }
        }
        catch (Exception exception) when (exception is OperationCanceledException or IOException or ObjectDisposedException)
        {
            // The connection or the shell went away.
        }

        await hub.Clients.Client(connectionId).SendAsync("Exited");
        await CloseAsync(connectionId);
    }

    private sealed record RunningTerminal(ITerminalSession Session, CancellationTokenSource Cancellation);
}
