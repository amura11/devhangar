using Docker.DotNet.Models;

namespace DevHangar.Updater;

/// <summary>
/// The few Docker operations the update needs.
/// </summary>
public interface IDockerHost
{
    Task<ContainerInspectResponse> InspectContainerAsync(string nameOrId, CancellationToken cancellationToken);

    Task<ImageInspectResponse> InspectImageAsync(string reference, CancellationToken cancellationToken);

    Task PullImageAsync(string reference, CancellationToken cancellationToken);

    Task RenameContainerAsync(string nameOrId, string newName, CancellationToken cancellationToken);

    Task StopContainerAsync(string nameOrId, CancellationToken cancellationToken);

    Task<string> CreateContainerAsync(CreateContainerParameters parameters, CancellationToken cancellationToken);

    Task StartContainerAsync(string nameOrId, CancellationToken cancellationToken);

    Task RemoveContainerAsync(string nameOrId, CancellationToken cancellationToken);

    /// <summary>
    /// True once the container reports healthy. When the image has no health check, true once it has stayed running for a while.
    /// False when it exits, turns unhealthy or the timeout passes.
    /// </summary>
    Task<bool> WaitUntilHealthyAsync(string nameOrId, TimeSpan timeout, CancellationToken cancellationToken);
}
