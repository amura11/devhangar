using System.Text.RegularExpressions;
using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;
using DevHangar.Core.Workspaces;

namespace DevHangar.Core.EnvVars;

public sealed partial class EnvironmentApplier(IEnvironmentResolver resolver, IContainerEngine containers) : IEnvironmentApplier
{
    private const string RootUser = "root";

    public async Task ApplyAsync(Workspace workspace, string containerId, ILogSink log, CancellationToken cancellationToken)
    {
        var variables = await resolver.ResolveAsync(workspace.Id, cancellationToken);

        try
        {
            var result = variables.Count == 0
                ? await RemoveAsync(containerId, cancellationToken)
                : await WriteAsync(containerId, variables, cancellationToken);

            if (result.ExitCode != 0)
            {
                log.Write(new LogLine(LogChannel.Stderr, $"Could not apply environment variables inside the container (exit code {result.ExitCode})."));
            }
        }
        catch (DevHangarException exception)
        {
            log.Write(new LogLine(LogChannel.Stderr, $"Could not apply environment variables inside the container: {exception.Message}"));
        }
    }

    /// <summary>
    /// The script is sent on standard input so no value ever appears in a command line. Mode 600, owned by the remote user.
    /// </summary>
    public static string BuildWriteCommand(string? remoteUser)
    {
        var command = $"mkdir -p /etc/profile.d && umask 077 && cat > {ProfileScript.Path}";

        if (remoteUser is not null && remoteUser != RootUser && SafeUserName().IsMatch(remoteUser))
        {
            command += $" && chown {remoteUser} {ProfileScript.Path}";
        }

        return command;
    }

    private async Task<ContainerExecResult> WriteAsync(string containerId, IReadOnlyDictionary<string, string> variables, CancellationToken cancellationToken)
    {
        var details = await containers.InspectAsync(containerId, cancellationToken);
        details.Labels.TryGetValue(DevcontainerMetadata.LabelName, out var label);
        var metadata = DevcontainerMetadata.Parse(label);

        var script = ProfileScript.Build(variables);
        var command = BuildWriteCommand(metadata.RemoteUser);

        return await containers.ExecAsync(containerId, RootUser, ["sh", "-c", command], script, cancellationToken);
    }

    private Task<ContainerExecResult> RemoveAsync(string containerId, CancellationToken cancellationToken)
    {
        return containers.ExecAsync(containerId, RootUser, ["rm", "-f", ProfileScript.Path], null, cancellationToken);
    }

    [GeneratedRegex("^[A-Za-z0-9_][A-Za-z0-9_.-]*$", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex SafeUserName();
}
