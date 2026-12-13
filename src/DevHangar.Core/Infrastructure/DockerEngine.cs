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

    public async Task<IReadOnlyList<ComposeService>> ListComposeServicesAsync(string containerId, CancellationToken cancellationToken)
    {
        var inspected = await _client.Containers.InspectContainerAsync(containerId, cancellationToken);
        var labels = inspected.Config.Labels;

        if (labels is null || !labels.TryGetValue(Labels.ComposeProject, out var project))
        {
            return [];
        }

        var parameters = new ContainersListParameters
        {
            All = true,
            Filters = new Dictionary<string, IDictionary<string, bool>>
            {
                ["label"] = new Dictionary<string, bool> { [$"{Labels.ComposeProject}={project}"] = true },
            },
        };

        var containers = await _client.Containers.ListContainersAsync(parameters, cancellationToken);
        var services = new List<ComposeService>();

        foreach (var container in containers)
        {
            services.Add(ToComposeService(container, project, inspected.ID));
        }

        return services.OrderByDescending(service => service.IsPrimary).ThenBy(service => service.ServiceName, StringComparer.Ordinal).ToList();
    }

    private static ComposeService ToComposeService(ContainerListResponse container, string project, string primaryId)
    {
        var name = container.Names?.FirstOrDefault() ?? "";
        container.Labels.TryGetValue(Labels.ComposeService, out var serviceName);
        var info = new ContainerInfo(container.ID, name.TrimStart('/'), container.State);

        return new ComposeService(project, serviceName ?? name.TrimStart('/'), info, container.Image, container.ID == primaryId);
    }

    public async Task RemoveComposeNetworksAsync(string project, CancellationToken cancellationToken)
    {
        var parameters = new NetworksListParameters
        {
            Filters = new Dictionary<string, IDictionary<string, bool>>
            {
                ["label"] = new Dictionary<string, bool> { [$"{Labels.ComposeProject}={project}"] = true },
            },
        };

        var networks = await _client.Networks.ListNetworksAsync(parameters, cancellationToken);

        foreach (var network in networks)
        {
            await TryRemoveNetworkAsync(network.ID, cancellationToken);
        }
    }

    private async Task TryRemoveNetworkAsync(string networkId, CancellationToken cancellationToken)
    {
        try
        {
            await _client.Networks.DeleteNetworkAsync(networkId, cancellationToken);
        }
        catch (DockerApiException exception) when (exception.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Conflict)
        {
            // Already gone, or still in use by something outside this project.
        }
    }

    public async Task<ContainerUsage> GetUsageAsync(string containerId, CancellationToken cancellationToken)
    {
        var stats = await ReadStatsAsync(containerId, cancellationToken);
        var execs = await CountRunningExecsAsync(containerId, cancellationToken);

        var memory = (long)stats.MemoryStats.Usage;
        var limit = (long)stats.MemoryStats.Limit;

        return new ContainerUsage(CalculateCpuPercent(stats), memory, limit, execs);
    }

    public async Task<ContainerDetails> InspectAsync(string containerId, CancellationToken cancellationToken)
    {
        var inspected = await _client.Containers.InspectContainerAsync(containerId, cancellationToken);
        var labels = inspected.Config.Labels ?? new Dictionary<string, string>();
        var ports = ReadPorts(inspected);

        return new ContainerDetails(new Dictionary<string, string>(labels), ports);
    }

    public async Task<ContainerExecResult> ExecAsync(
        string containerId,
        string user,
        IReadOnlyList<string> command,
        string? standardInput,
        CancellationToken cancellationToken)
    {
        var parameters = new ContainerExecCreateParameters
        {
            AttachStdin = standardInput is not null,
            AttachStdout = true,
            AttachStderr = true,
            Tty = false,
            User = user,
            Cmd = command.ToList(),
        };

        var created = await _client.Exec.ExecCreateContainerAsync(containerId, parameters, cancellationToken);
        using var stream = await _client.Exec.StartAndAttachContainerExecAsync(created.ID, false, cancellationToken);

        if (standardInput is not null)
        {
            var bytes = System.Text.Encoding.UTF8.GetBytes(standardInput);
            await stream.WriteAsync(bytes, 0, bytes.Length, cancellationToken);
            stream.CloseWrite();
        }

        var (output, errors) = await stream.ReadOutputToEndAsync(cancellationToken);
        var inspected = await _client.Exec.InspectContainerExecAsync(created.ID, cancellationToken);

        return new ContainerExecResult(inspected.ExitCode, output + errors);
    }

    public async Task<ITerminalSession> OpenTerminalAsync(
        string containerId,
        string? user,
        string? workingDirectory,
        int columns,
        int rows,
        CancellationToken cancellationToken)
    {
        var parameters = new ContainerExecCreateParameters
        {
            AttachStdin = true,
            AttachStdout = true,
            AttachStderr = true,
            Tty = true,
            Cmd = ["/bin/sh", "-c", "command -v bash >/dev/null 2>&1 && exec bash -l || exec sh -l"],
            User = user,
            WorkingDir = workingDirectory,
        };

        var created = await _client.Exec.ExecCreateContainerAsync(containerId, parameters, cancellationToken);
        var stream = await _client.Exec.StartAndAttachContainerExecAsync(created.ID, true, cancellationToken);
        var session = new DockerTerminalSession(_client, created.ID, stream);

        await session.ResizeAsync(columns, rows, cancellationToken);

        return session;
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

    private static double CalculateCpuPercent(ContainerStatsResponse stats)
    {
        var cpuDelta = (double)stats.CPUStats.CPUUsage.TotalUsage - stats.PreCPUStats.CPUUsage.TotalUsage;
        var systemDelta = (double)stats.CPUStats.SystemUsage - stats.PreCPUStats.SystemUsage;

        if (cpuDelta <= 0 || systemDelta <= 0)
        {
            return 0;
        }

        var cpuCount = stats.CPUStats.OnlineCPUs > 0 ? stats.CPUStats.OnlineCPUs : 1;

        return cpuDelta / systemDelta * cpuCount * 100.0;
    }

    private async Task<ContainerStatsResponse> ReadStatsAsync(string containerId, CancellationToken cancellationToken)
    {
        var completion = new TaskCompletionSource<ContainerStatsResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        var progress = new Progress<ContainerStatsResponse>(response => completion.TrySetResult(response));
        var parameters = new ContainerStatsParameters { Stream = false };

        await _client.Containers.GetContainerStatsAsync(containerId, parameters, progress, cancellationToken);

        return await completion.Task.WaitAsync(cancellationToken);
    }

    private async Task<int> CountRunningExecsAsync(string containerId, CancellationToken cancellationToken)
    {
        var inspected = await _client.Containers.InspectContainerAsync(containerId, cancellationToken);
        var running = 0;

        foreach (var execId in inspected.ExecIDs ?? [])
        {
            var exec = await _client.Exec.InspectContainerExecAsync(execId, cancellationToken);

            if (exec.Running)
            {
                running++;
            }
        }

        return running;
    }

    private static List<ContainerPort> ReadPorts(ContainerInspectResponse inspected)
    {
        var ports = new List<ContainerPort>();
        var bindings = inspected.NetworkSettings?.Ports;

        foreach (var exposed in inspected.Config.ExposedPorts?.Keys ?? [])
        {
            var parts = exposed.Split('/');
            var containerPort = int.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture);
            var protocol = parts.Length > 1 ? parts[1] : "tcp";
            var hostPort = ReadHostPort(bindings, exposed);

            ports.Add(new ContainerPort(containerPort, protocol, hostPort));
        }

        return ports;
    }

    private static int? ReadHostPort(IDictionary<string, IList<PortBinding>>? bindings, string exposed)
    {
        if (bindings is null || !bindings.TryGetValue(exposed, out var list) || list is null || list.Count == 0)
        {
            return null;
        }

        return int.TryParse(list[0].HostPort, System.Globalization.CultureInfo.InvariantCulture, out var hostPort) ? hostPort : null;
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
