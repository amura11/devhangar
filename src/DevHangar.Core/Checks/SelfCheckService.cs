using DevHangar.Core.Abstractions;
using DevHangar.Core.Ssh;

namespace DevHangar.Core.Checks;

public sealed class SelfCheckService(
    IContainerEngine containers,
    IDataDirectoryProbe dataDirectory,
    IProcessRunner processRunner,
    DevHangarOptions options,
    SshServerStatus sshServer) : ISelfCheckService
{
    public async Task<IReadOnlyList<SystemCheck>> RunAsync(CancellationToken cancellationToken)
    {
        var checks = new List<SystemCheck>
        {
            await CheckDockerAsync(cancellationToken),
            await CheckSamePathAsync(cancellationToken),
            CheckAuthentication(),
            CheckSshServer(),
            CheckSshAgent(),
            await CheckToolAsync("git", "git", ["--version"], cancellationToken),
            await CheckToolAsync("ssh client", "ssh", ["-V"], cancellationToken),
            await CheckToolAsync("devcontainer CLI", options.DevcontainerCli, ["--version"], cancellationToken),
            await CheckToolAsync("docker CLI", "docker", ["--version"], cancellationToken),
        };

        return checks;
    }

    private async Task<SystemCheck> CheckDockerAsync(CancellationToken cancellationToken)
    {
        try
        {
            var version = await containers.GetVersionAsync(cancellationToken);

            return new SystemCheck("Docker daemon", CheckStatus.Pass, $"Engine {version}");
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return new SystemCheck("Docker daemon", CheckStatus.Fail, $"Cannot reach Docker at {options.DockerHost}: {exception.Message}");
        }
    }

    private async Task<SystemCheck> CheckSamePathAsync(CancellationToken cancellationToken)
    {
        const string name = "Data directory (same-path rule)";
        SentinelFile sentinel;

        try
        {
            sentinel = dataDirectory.CreateSentinel();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return new SystemCheck(name, CheckStatus.Fail, $"{options.DataDir} is not writable: {exception.Message}");
        }

        try
        {
            var seen = await containers.ReadFileThroughBindMountAsync(sentinel.Directory, sentinel.FileName, cancellationToken);

            return seen.Trim() == sentinel.Content
                ? new SystemCheck(name, CheckStatus.Pass, $"{options.DataDir} is the same path inside and outside the container")
                : new SystemCheck(name, CheckStatus.Fail, SamePathHint(sentinel.Directory));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return new SystemCheck(name, CheckStatus.Fail, $"The test container failed: {exception.Message}. {SamePathHint(sentinel.Directory)}");
        }
        finally
        {
            dataDirectory.Remove(sentinel);
        }
    }

    private SystemCheck CheckSshServer()
    {
        const string name = "SSH server (VS Code)";

        if (options.SshPort <= 0)
        {
            return new SystemCheck(name, CheckStatus.Pass, "Turned off. VS Code connects through the host's own SSH.");
        }

        if (sshServer.Running)
        {
            return new SystemCheck(name, CheckStatus.Pass, $"Listening on port {options.SshPort} inside the container. Publish that port to reach it.");
        }

        var reason = sshServer.Error ?? "It has not started yet.";

        return new SystemCheck(name, CheckStatus.Warn, $"The built-in SSH server is not running: {reason}");
    }

    private SystemCheck CheckAuthentication()
    {
        if (options.AuthRequired)
        {
            return new SystemCheck("Authentication", CheckStatus.Pass, "The UI and API need the admin password.");
        }

        return new SystemCheck(
            "Authentication",
            CheckStatus.Warn,
            "Turned off (DEVHANGAR_AUTH=disabled). Anyone who can reach this port controls the host. Keep it behind your own authentication.");
    }

    private SystemCheck CheckSshAgent()
    {
        var socket = options.SshAuthSock;

        if (string.IsNullOrEmpty(socket))
        {
            return new SystemCheck("SSH agent", CheckStatus.Pass, "No host agent mounted (optional). Use an SSH key or token credential in Settings for private repos.");
        }

        return File.Exists(socket)
            ? new SystemCheck("SSH agent", CheckStatus.Pass, socket)
            : new SystemCheck("SSH agent", CheckStatus.Fail, $"The agent socket {socket} does not exist. Check the bind mount and `loginctl enable-linger`.");
    }

    private async Task<SystemCheck> CheckToolAsync(string name, string fileName, string[] arguments, CancellationToken cancellationToken)
    {
        try
        {
            var sink = new Infrastructure.StringLogSink();
            var result = await processRunner.RunAsync(new ProcessRequest(fileName, arguments), sink, cancellationToken);
            var firstLine = FirstLine(result.Stdout, sink.ToString());

            return result.ExitCode == 0
                ? new SystemCheck(name, CheckStatus.Pass, firstLine)
                : new SystemCheck(name, CheckStatus.Fail, $"`{fileName}` exited with code {result.ExitCode}");
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return new SystemCheck(name, CheckStatus.Fail, $"`{fileName}` was not found on the PATH");
        }
    }

    private static string FirstLine(string stdout, string stderr)
    {
        var text = string.IsNullOrWhiteSpace(stdout) ? stderr : stdout;
        var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return lines.Length == 0 ? "ok" : lines[0];
    }

    private string SamePathHint(string directory)
    {
        return $"The Docker daemon does not see {directory} the way DevHangar does. Mount DEVHANGAR_DATA_DIR ({options.DataDir}) at the same absolute path inside and outside the container, or set DEVHANGAR_HOST_DATA_DIR to its path on the host.";
    }
}
