using System.Collections.ObjectModel;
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

    public Task<string> GetVersionAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult("fake");
    }
}
