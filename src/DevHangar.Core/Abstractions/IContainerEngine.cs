namespace DevHangar.Core.Abstractions;

/// <summary>
/// The Docker daemon. Containers are always found by label, never by name (design §5.4).
/// </summary>
public interface IContainerEngine
{
    Task<ContainerInfo?> FindWorkspaceContainerAsync(Guid workspaceId, CancellationToken cancellationToken);

    /// <summary>
    /// Renames the container to the given name, adding a numeric suffix if the name is taken. Returns the final name.
    /// </summary>
    Task<string> RenameAsync(string containerId, string preferredName, CancellationToken cancellationToken);

    Task StopAsync(string containerId, CancellationToken cancellationToken);

    Task RemoveAsync(string containerId, CancellationToken cancellationToken);

    Task<ContainerUsage> GetUsageAsync(string containerId, CancellationToken cancellationToken);

    Task<ContainerDetails> InspectAsync(string containerId, CancellationToken cancellationToken);

    Task<ITerminalSession> OpenTerminalAsync(
        string containerId,
        string? user,
        string? workingDirectory,
        int columns,
        int rows,
        CancellationToken cancellationToken);

    Task<string> GetVersionAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<ManagedContainer>> ListManagedContainersAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Streams start, die and destroy events of DevHangar's containers. Ends when the daemon connection drops.
    /// </summary>
    IAsyncEnumerable<ContainerEvent> WatchAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Runs a throwaway container that bind-mounts a host directory and returns the text of one file in it,
    /// to prove the same-path rule holds (design §5.2).
    /// </summary>
    Task<string> ReadFileThroughBindMountAsync(string hostDirectory, string fileName, CancellationToken cancellationToken);
}
