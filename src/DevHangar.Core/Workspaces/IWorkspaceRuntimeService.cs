using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Workspaces;

/// <summary>
/// Looks at a running workspace's container: its ports and its interactive terminal.
/// </summary>
public interface IWorkspaceRuntimeService
{
    Task<IReadOnlyList<PortView>> GetPortsAsync(string idOrSlug, CancellationToken cancellationToken);

    Task<ITerminalSession> OpenTerminalAsync(string idOrSlug, int columns, int rows, CancellationToken cancellationToken);
}
