using System.Net;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using DevHangar.Core.Abstractions;
using Docker.DotNet;
using Docker.DotNet.Models;

namespace DevHangar.Core.Infrastructure;

public sealed class DockerEngine(DevHangarOptions options) : IContainerEngine, IDisposable
{
    private const int MaxRenameAttempts = 100;
    private const int StopTimeoutSeconds = 30;
    private const string ProbeImage = "busybox:stable";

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

    public async Task<IReadOnlyList<ManagedContainer>> ListManagedContainersAsync(CancellationToken cancellationToken)
    {
        var parameters = new ContainersListParameters
        {
            All = true,
            Filters = new Dictionary<string, IDictionary<string, bool>>
            {
                ["label"] = new Dictionary<string, bool> { [$"{Labels.Managed}=true"] = true },
            },
        };

        var containers = await _client.Containers.ListContainersAsync(parameters, cancellationToken);
        var managed = new List<ManagedContainer>();

        foreach (var container in containers)
        {
            var workspaceId = ReadWorkspaceId(container.Labels);

            if (workspaceId is null)
            {
                continue;
            }

            var name = container.Names?.FirstOrDefault() ?? "";
            managed.Add(new ManagedContainer(workspaceId.Value, new ContainerInfo(container.ID, name.TrimStart('/'), container.State)));
        }

        return managed;
    }

    public async IAsyncEnumerable<ContainerEvent> WatchAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var channel = Channel.CreateUnbounded<ContainerEvent>();
        var monitor = MonitorAsync(channel.Writer, cancellationToken);

        await foreach (var containerEvent in channel.Reader.ReadAllAsync(cancellationToken))
        {
            yield return containerEvent;
        }

        await monitor;
    }

    public async Task<string> ReadFileThroughBindMountAsync(string hostDirectory, string fileName, CancellationToken cancellationToken)
    {
        await EnsureProbeImageAsync(cancellationToken);

        var parameters = new CreateContainerParameters
        {
            Image = ProbeImage,
            Cmd = ["cat", $"/probe/{fileName}"],
            HostConfig = new HostConfig { Binds = [$"{hostDirectory}:/probe:ro"] },
        };

        var created = await _client.Containers.CreateContainerAsync(parameters, cancellationToken);

        try
        {
            await _client.Containers.StartContainerAsync(created.ID, new ContainerStartParameters(), cancellationToken);
            await _client.Containers.WaitContainerAsync(created.ID, cancellationToken);

            return await ReadStdoutAsync(created.ID, cancellationToken);
        }
        finally
        {
            await RemoveAsync(created.ID, CancellationToken.None);
        }
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    private static Guid? ReadWorkspaceId(IDictionary<string, string>? labels)
    {
        if (labels is null || !labels.TryGetValue(Labels.Workspace, out var text))
        {
            return null;
        }

        return Guid.TryParse(text, out var id) ? id : null;
    }

    private async Task MonitorAsync(ChannelWriter<ContainerEvent> writer, CancellationToken cancellationToken)
    {
        var parameters = new ContainerEventsParameters
        {
            Filters = new Dictionary<string, IDictionary<string, bool>>
            {
                ["type"] = new Dictionary<string, bool> { ["container"] = true },
                ["label"] = new Dictionary<string, bool> { [$"{Labels.Managed}=true"] = true },
                ["event"] = new Dictionary<string, bool> { ["start"] = true, ["die"] = true, ["destroy"] = true },
            },
        };

        var progress = new Progress<Message>(message => PublishEvent(writer, message));

        try
        {
            await _client.System.MonitorEventsAsync(parameters, progress, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // Shutting down.
        }
        catch (Exception exception) when (exception is DockerApiException or HttpRequestException or IOException)
        {
            // The connection dropped. Completing the stream lets the caller reconnect.
        }
        finally
        {
            writer.TryComplete();
        }
    }

    private static void PublishEvent(ChannelWriter<ContainerEvent> writer, Message message)
    {
        var workspaceId = ReadWorkspaceId(message.Actor?.Attributes);

        if (workspaceId is null)
        {
            return;
        }

        writer.TryWrite(new ContainerEvent(workspaceId.Value, message.Action));
    }

    private async Task EnsureProbeImageAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _client.Images.InspectImageAsync(ProbeImage, cancellationToken);
        }
        catch (DockerImageNotFoundException)
        {
            var parameters = new ImagesCreateParameters { FromImage = "busybox", Tag = "stable" };

            await _client.Images.CreateImageAsync(parameters, null, new Progress<JSONMessage>(), cancellationToken);
        }
    }

    private async Task<string> ReadStdoutAsync(string containerId, CancellationToken cancellationToken)
    {
        var parameters = new ContainerLogsParameters { ShowStdout = true, ShowStderr = true };
        using var stream = await _client.Containers.GetContainerLogsAsync(containerId, false, parameters, cancellationToken);
        var (stdout, _) = await stream.ReadOutputToEndAsync(cancellationToken);

        return stdout;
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
