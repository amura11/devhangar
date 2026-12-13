namespace DevHangar.Core.Abstractions;

/// <summary>
/// An interactive shell in a container, backing the browser terminal.
/// </summary>
public interface ITerminalSession : IAsyncDisposable
{
    /// <summary>
    /// Reads output into the buffer. Returns 0 when the shell has exited.
    /// </summary>
    Task<int> ReadAsync(byte[] buffer, CancellationToken cancellationToken);

    Task WriteAsync(byte[] data, CancellationToken cancellationToken);

    Task ResizeAsync(int columns, int rows, CancellationToken cancellationToken);
}
