using System.Collections.ObjectModel;
using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Tests.Fakes;

public sealed class FakeDevcontainerCli : IDevcontainerCli
{
    public bool RepoHasConfig { get; set; } = true;

    public Collection<DevcontainerUpRequest> UpRequests { get; } = [];

    public bool HasRepoConfig(string workspaceFolder)
    {
        return RepoHasConfig;
    }

    public Task<DevcontainerUpResult> UpAsync(DevcontainerUpRequest request, ILogSink log, CancellationToken cancellationToken)
    {
        UpRequests.Add(request);

        return Task.FromResult(new DevcontainerUpResult("container-1", "/workspaces/demo"));
    }
}
