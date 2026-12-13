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

    /// <summary>
    /// Lists every container in the same Docker Compose project as the given container, the container itself included.
    /// Returns an empty list when the container is not part of a compose project.
    /// </summary>
    Task<IReadOnlyList<ComposeService>> ListComposeServicesAsync(string containerId, CancellationToken cancellationToken);

    /// <summary>
    /// Removes the networks of a compose project once its containers are gone. Named volumes are kept on purpose,
    /// so a database's data survives a delete and rebuild.
    /// </summary>
    Task RemoveComposeNetworksAsync(string project, CancellationToken cancellationToken);

    Task<ContainerUsage> GetUsageAsync(string containerId, CancellationToken cancellationToken);

    Task<ContainerDetails> InspectAsync(string containerId, CancellationToken cancellationToken);

    /// <summary>
    /// Runs a command inside the container as the given user, without a terminal. The text, if any, is written to its
    /// standard input, which keeps secrets out of the command line.
    /// </summary>
    Task<ContainerExecResult> ExecAsync(string containerId, string user, IReadOnlyList<string> command, string? standardInput, CancellationToken cancellationToken);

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
