using System.Collections.ObjectModel;
using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Tests.Fakes;

public sealed class FakeDevcontainerCli : IDevcontainerCli
{
    public bool RepoHasConfig { get; set; } = true;

    public string? RepoConfigContent { get; set; } = "{ \"image\": \"repo\" }";

    public ConfigValidation Validation { get; set; } = new(true, null);

    public Collection<DevcontainerUpRequest> UpRequests { get; } = [];

    public bool HasRepoConfig(string workspaceFolder)
    {
        return RepoHasConfig;
    }

    public string? ReadRepoConfig(string workspaceFolder)
    {
        return RepoHasConfig ? RepoConfigContent : null;
    }

    public Task<ConfigValidation> ValidateConfigAsync(string content, CancellationToken cancellationToken)
    {
        return Task.FromResult(Validation);
    }

    public Task<DevcontainerUpResult> UpAsync(DevcontainerUpRequest request, ILogSink log, CancellationToken cancellationToken)
    {
        UpRequests.Add(request);

        return Task.FromResult(new DevcontainerUpResult("container-1", "/workspaces/demo"));
    }
}
