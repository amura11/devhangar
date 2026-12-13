namespace DevHangar.Core.Abstractions;

public interface IDevcontainerCli
{
    /// <summary>
    /// Returns true when the repo carries its own devcontainer config (a Repo Config, design §3).
    /// </summary>
    bool HasRepoConfig(string workspaceFolder);

    /// <summary>
    /// The text of the repo's own devcontainer config, or null when it has none.
    /// </summary>
    string? ReadRepoConfig(string workspaceFolder);

    /// <summary>
    /// Checks a config with `devcontainer read-configuration` so mistakes show up before saving (design §6.3).
    /// </summary>
    Task<ConfigValidation> ValidateConfigAsync(string content, CancellationToken cancellationToken);

    Task<DevcontainerUpResult> UpAsync(DevcontainerUpRequest request, ILogSink log, CancellationToken cancellationToken);
}
