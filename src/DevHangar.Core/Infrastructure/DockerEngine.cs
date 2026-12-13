using System.Net;
using DevHangar.Core.Abstractions;
using Docker.DotNet;
using Docker.DotNet.Models;

namespace DevHangar.Core.Infrastructure;

public sealed class DockerEngine(DevHangarOptions options) : IContainerEngine, IDisposable
{
    private const int MaxRenameAttempts = 100;
    private const int StopTimeoutSeconds = 30;

    private readonly DockerClient _client = new DockerClientConfiguration(new Uri(options.DockerHost)).CreateClient();

    public async Task<ContainerInfo?> FindWorkspaceContainerAsync(Guid workspaceId, CancellationToken cancellationToken)
    {
        var parameters = new ContainersListParameters
        {
            All = true,
            Filters = new Dictionary<string, IDictionary<string, bool>>
            {
                ["label"] = new Dictionary<string, bool> { [$"{Labels.Workspace}={workspaceId}"] = true },
            },
        };

        var containers = await _client.Containers.ListContainersAsync(parameters, cancellationToken);
        var container = containers.FirstOrDefault();

        if (container is null)
        {
            return null;
        }

        var name = container.Names?.FirstOrDefault() ?? "";

        return new ContainerInfo(container.ID, name.TrimStart('/'), container.State);
    }

    public async Task<string> RenameAsync(string containerId, string preferredName, CancellationToken cancellationToken)
    {
        var inspected = await _client.Containers.InspectContainerAsync(containerId, cancellationToken);
        var currentName = inspected.Name.TrimStart('/');

        if (currentName == preferredName)
        {
            return currentName;
        }

        for (var attempt = 1; attempt <= MaxRenameAttempts; attempt++)
        {
            var candidate = attempt == 1 ? preferredName : $"{preferredName}-{attempt}";

            if (await TryRenameAsync(containerId, candidate, cancellationToken))
            {
                return candidate;
            }
        }

        throw new DevHangarException($"Could not find a free container name starting with '{preferredName}'.");
    }

    public async Task StopAsync(string containerId, CancellationToken cancellationToken)
    {
        var parameters = new ContainerStopParameters { WaitBeforeKillSeconds = StopTimeoutSeconds };

        try
        {
            await _client.Containers.StopContainerAsync(containerId, parameters, cancellationToken);
        }
        catch (DockerApiException exception) when (exception.StatusCode == HttpStatusCode.NotModified)
        {
            // Already stopped.
        }
    }

    public async Task RemoveAsync(string containerId, CancellationToken cancellationToken)
    {
        var parameters = new ContainerRemoveParameters { Force = true };

        try
        {
            await _client.Containers.RemoveContainerAsync(containerId, parameters, cancellationToken);
        }
        catch (DockerApiException exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            // Already gone.
        }
    }

    public async Task<string> GetVersionAsync(CancellationToken cancellationToken)
    {
        var version = await _client.System.GetVersionAsync(cancellationToken);

        return version.Version;
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    private async Task<bool> TryRenameAsync(string containerId, string newName, CancellationToken cancellationToken)
    {
        var parameters = new ContainerRenameParameters { NewName = newName };

        try
        {
            await _client.Containers.RenameContainerAsync(containerId, parameters, cancellationToken);

            return true;
        }
        catch (DockerApiException exception) when (exception.StatusCode == HttpStatusCode.Conflict)
        {
            return false;
        }
    }
}
