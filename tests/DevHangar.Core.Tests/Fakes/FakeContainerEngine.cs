using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Tests.Fakes;

public sealed class FakeContainerEngine : IContainerEngine
{
    public ContainerInfo? Existing { get; set; }

    public Collection<string> Renames { get; } = [];

    public Collection<string> Stopped { get; } = [];

    public Collection<string> Removed { get; } = [];

    public Task<ContainerInfo?> FindWorkspaceContainerAsync(Guid workspaceId, CancellationToken cancellationToken)
    {
        return Task.FromResult(Existing);
    }

    public Task<string> RenameAsync(string containerId, string preferredName, CancellationToken cancellationToken)
    {
        Renames.Add(preferredName);

        return Task.FromResult(preferredName);
    }

    public Task StopAsync(string containerId, CancellationToken cancellationToken)
    {
        Stopped.Add(containerId);

        return Task.CompletedTask;
    }

    public Task RemoveAsync(string containerId, CancellationToken cancellationToken)
    {
        Removed.Add(containerId);

        return Task.CompletedTask;
    }

    public Collection<ManagedContainer> Managed { get; } = [];

    public string ProbeResult { get; set; } = "";

    public Task<IReadOnlyList<ManagedContainer>> ListManagedContainersAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult<IReadOnlyList<ManagedContainer>>(Managed.ToList());
    }

    public async IAsyncEnumerable<ContainerEvent> WatchAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await Task.CompletedTask;

        yield break;
    }

    public Task<string> ReadFileThroughBindMountAsync(string hostDirectory, string fileName, CancellationToken cancellationToken)
    {
        return Task.FromResult(ProbeResult);
    }

    public Task<string> GetVersionAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult("fake");
    }

    public ContainerUsage Usage { get; set; } = new(0, 0, 0, 0);

    public ContainerDetails Details { get; set; } = new(new Dictionary<string, string>(), []);

    public Task<ContainerUsage> GetUsageAsync(string containerId, CancellationToken cancellationToken)
    {
        return Task.FromResult(Usage);
    }

    public Task<ContainerDetails> InspectAsync(string containerId, CancellationToken cancellationToken)
    {
        return Task.FromResult(Details);
    }

    public Collection<ExecCall> ExecCalls { get; } = [];

    public long ExecExitCode { get; set; }

    public Task<ContainerExecResult> ExecAsync(string containerId, string user, IReadOnlyList<string> command, string? standardInput, CancellationToken cancellationToken)
    {
        ExecCalls.Add(new ExecCall(user, command.ToList(), standardInput));

        return Task.FromResult(new ContainerExecResult(ExecExitCode, ""));
    }

    public Task<ITerminalSession> OpenTerminalAsync(string containerId, string? user, string? workingDirectory, int columns, int rows, CancellationToken cancellationToken)
    {
        throw new NotSupportedException();
    }

    public Collection<ComposeService> Services { get; } = [];

    public Collection<string> RemovedNetworks { get; } = [];

    public Task<IReadOnlyList<ComposeService>> ListComposeServicesAsync(string containerId, CancellationToken cancellationToken)
    {
        return Task.FromResult<IReadOnlyList<ComposeService>>(Services.ToList());
    }

    public Task RemoveComposeNetworksAsync(string project, CancellationToken cancellationToken)
    {
        RemovedNetworks.Add(project);

        return Task.CompletedTask;
    }
}

public record ExecCall(string User, IReadOnlyList<string> Command, string? StandardInput);
