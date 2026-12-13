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

    /// <summary>
    /// Runs a command inside the workspace's container as its remote user. Throws when the command fails.
    /// </summary>
    Task ExecAsync(DevcontainerExecRequest request, ILogSink log, CancellationToken cancellationToken);

    /// <summary>
    /// Downloads an official Template and applies it into a scratch folder, whose .devcontainer directory is returned.
    /// The caller removes the scratch folder.
    /// </summary>
    Task<string> ApplyTemplateAsync(string templateId, string optionsJson, ILogSink log, CancellationToken cancellationToken);

    Task<DevcontainerUpResult> UpAsync(DevcontainerUpRequest request, ILogSink log, CancellationToken cancellationToken);
}
