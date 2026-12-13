using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Status;

public sealed class SystemService(IContainerEngine containers, DevHangarOptions options) : ISystemService
{
    public async Task<SystemStatus> GetStatusAsync(CancellationToken cancellationToken)
    {
        string? dockerVersion = null;
        string? dockerError = null;

        try
        {
            dockerVersion = await containers.GetVersionAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            dockerError = exception.Message;
        }

        var socket = options.SshAuthSock;
        var agentAvailable = !string.IsNullOrEmpty(socket) && File.Exists(socket);

        return new SystemStatus(options.DataDir, dockerVersion, dockerError, socket, agentAvailable);
    }
}
