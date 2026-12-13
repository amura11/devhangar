using Docker.DotNet;
using Docker.DotNet.Models;

namespace DevHangar.Updater;

public sealed class DockerHost(Uri dockerUri, TimeProvider timeProvider) : IDockerHost, IDisposable
{
    private const int StopTimeoutSeconds = 30;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan StableRunTime = TimeSpan.FromSeconds(15);

    private readonly DockerClient _client = new DockerClientConfiguration(dockerUri).CreateClient();

    public Task<ContainerInspectResponse> InspectContainerAsync(string nameOrId, CancellationToken cancellationToken)
    {
        return _client.Containers.InspectContainerAsync(nameOrId, cancellationToken);
    }

    public Task<ImageInspectResponse> InspectImageAsync(string reference, CancellationToken cancellationToken)
    {
        return _client.Images.InspectImageAsync(reference, cancellationToken);
    }

    public Task PullImageAsync(string reference, CancellationToken cancellationToken)
    {
        var parameters = new ImagesCreateParameters { FromImage = reference };

        return _client.Images.CreateImageAsync(parameters, null, new Progress<JSONMessage>(), cancellationToken);
    }

    public Task RenameContainerAsync(string nameOrId, string newName, CancellationToken cancellationToken)
    {
        return _client.Containers.RenameContainerAsync(nameOrId, new ContainerRenameParameters { NewName = newName }, cancellationToken);
    }

    public async Task StopContainerAsync(string nameOrId, CancellationToken cancellationToken)
    {
        var parameters = new ContainerStopParameters { WaitBeforeKillSeconds = StopTimeoutSeconds };

        await _client.Containers.StopContainerAsync(nameOrId, parameters, cancellationToken);
    }

    public async Task<string> CreateContainerAsync(CreateContainerParameters parameters, CancellationToken cancellationToken)
    {
        var created = await _client.Containers.CreateContainerAsync(parameters, cancellationToken);

        return created.ID;
    }

    public async Task StartContainerAsync(string nameOrId, CancellationToken cancellationToken)
    {
        await _client.Containers.StartContainerAsync(nameOrId, new ContainerStartParameters(), cancellationToken);
    }

    public Task RemoveContainerAsync(string nameOrId, CancellationToken cancellationToken)
    {
        return _client.Containers.RemoveContainerAsync(nameOrId, new ContainerRemoveParameters { Force = true }, cancellationToken);
    }

    public async Task<bool> WaitUntilHealthyAsync(string nameOrId, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var deadline = timeProvider.GetUtcNow() + timeout;
        var runningSince = timeProvider.GetUtcNow();

        while (timeProvider.GetUtcNow() < deadline)
        {
            var inspected = await _client.Containers.InspectContainerAsync(nameOrId, cancellationToken);
            var verdict = Judge(inspected.State, timeProvider.GetUtcNow() - runningSince);

            if (verdict is not null)
            {
                return verdict.Value;
            }

            await Task.Delay(PollInterval, timeProvider, cancellationToken);
        }

        return false;
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    /// <summary>
    /// True or false when the outcome is known, null while still waiting.
    /// </summary>
    private static bool? Judge(ContainerState state, TimeSpan runningFor)
    {
        if (!state.Running)
        {
            return false;
        }

        var health = state.Health?.Status;

        if (health == "healthy")
        {
            return true;
        }

        if (health == "unhealthy")
        {
            return false;
        }

        var hasHealthCheck = health is not null;

        return !hasHealthCheck && runningFor >= StableRunTime ? true : null;
    }
}
