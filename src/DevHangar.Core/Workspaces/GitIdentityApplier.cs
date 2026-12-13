using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;

namespace DevHangar.Core.Workspaces;

public sealed class GitIdentityApplier(IDevcontainerCli devcontainer, ISettingsStore settings, IWorkspaceFileSystem fileSystem)
    : IGitIdentityApplier
{
    public async Task ApplyAsync(Workspace workspace, string? configPath, ILogSink log, CancellationToken cancellationToken)
    {
        var name = workspace.GitUserName;
        var email = workspace.GitUserEmail;

        if (string.IsNullOrWhiteSpace(name))
        {
            name = await settings.GetAsync(Setting.DefaultGitNameKey, cancellationToken);
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            email = await settings.GetAsync(Setting.DefaultGitEmailKey, cancellationToken);
        }

        await SetAsync(workspace, configPath, "user.name", name, log, cancellationToken);
        await SetAsync(workspace, configPath, "user.email", email, log, cancellationToken);
    }

    private async Task SetAsync(Workspace workspace, string? configPath, string key, string? value, ILogSink log, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        var request = new DevcontainerExecRequest(
            workspace.Id,
            fileSystem.GetRepoDirectory(workspace.Slug),
            configPath,
            ["git", "config", "--global", key, value]);

        try
        {
            await devcontainer.ExecAsync(request, NullLogSink.Instance, cancellationToken);
        }
        catch (DevHangarException exception)
        {
            log.Write(new LogLine(LogChannel.Stderr, $"Could not set git {key} inside the container: {exception.Message}"));
        }
    }
}
