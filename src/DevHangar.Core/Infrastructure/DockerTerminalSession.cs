using DevHangar.Core.Abstractions;
using Docker.DotNet;
using Docker.DotNet.Models;

namespace DevHangar.Core.Infrastructure;

public sealed class DockerTerminalSession(DockerClient client, string execId, MultiplexedStream stream) : ITerminalSession
{
    public async Task<int> ReadAsync(byte[] buffer, CancellationToken cancellationToken)
    {
        var result = await stream.ReadOutputAsync(buffer, 0, buffer.Length, cancellationToken);

        return result.EOF ? 0 : result.Count;
    }

    public async Task WriteAsync(byte[] data, CancellationToken cancellationToken)
    {
        await stream.WriteAsync(data, 0, data.Length, cancellationToken);
    }

    public async Task ResizeAsync(int columns, int rows, CancellationToken cancellationToken)
    {
        var parameters = new ContainerResizeParameters { Width = columns, Height = rows };

        await client.Exec.ResizeContainerExecTtyAsync(execId, parameters, cancellationToken);
    }

    public ValueTask DisposeAsync()
    {
        stream.Dispose();

        return ValueTask.CompletedTask;
    }
}
