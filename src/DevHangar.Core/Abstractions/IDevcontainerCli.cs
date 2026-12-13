namespace DevHangar.Core.Abstractions;

public interface IDevcontainerCli
{
    /// <summary>
    /// Returns true when the repo carries its own devcontainer config (a Repo Config, design §3).
    /// </summary>
    bool HasRepoConfig(string workspaceFolder);

    Task<DevcontainerUpResult> UpAsync(DevcontainerUpRequest request, ILogSink log, CancellationToken cancellationToken);
}
