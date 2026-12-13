using System.Text.Json;
using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Infrastructure;

public sealed class DevcontainerCliClient(IProcessRunner processRunner, DevHangarOptions options) : IDevcontainerCli
{
    private static readonly string[] RepoConfigPaths =
    [
        ".devcontainer/devcontainer.json",
        ".devcontainer.json",
    ];

    public bool HasRepoConfig(string workspaceFolder)
    {
        foreach (var relativePath in RepoConfigPaths)
        {
            var fullPath = Path.Combine(workspaceFolder, relativePath);

            if (File.Exists(fullPath))
            {
                return true;
            }
        }

        return false;
    }

    public async Task<DevcontainerUpResult> UpAsync(DevcontainerUpRequest request, ILogSink log, CancellationToken cancellationToken)
    {
        var processRequest = new ProcessRequest(
            options.DevcontainerCli,
            BuildUpArguments(request),
            request.WorkspaceFolder);

        var processResult = await processRunner.RunAsync(processRequest, log, cancellationToken);
        var upResult = ParseUpResult(processResult.Stdout);

        if (processResult.ExitCode != 0 || upResult is null)
        {
            throw new DevHangarException($"devcontainer up failed (exit code {processResult.ExitCode}).");
        }

        return upResult;
    }

    private static List<string> BuildUpArguments(DevcontainerUpRequest request)
    {
        var arguments = new List<string>
        {
            "up",
            "--workspace-folder",
            request.WorkspaceFolder,
            "--id-label",
            $"{Labels.Workspace}={request.WorkspaceId}",
            "--id-label",
            $"{Labels.Managed}=true",
        };

        if (request.RemoveExistingContainer)
        {
            arguments.Add("--remove-existing-container");
        }

        if (request.BuildWithoutCache)
        {
            arguments.Add("--build-no-cache");
        }

        return arguments;
    }

    /// <summary>
    /// The CLI logs progress to stderr and prints one JSON result line to stdout.
    /// </summary>
    public static DevcontainerUpResult? ParseUpResult(string stdout)
    {
        var lines = stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        for (var index = lines.Length - 1; index >= 0; index--)
        {
            var line = lines[index].Trim();

            if (!line.StartsWith('{'))
            {
                continue;
            }

            return TryParseResultLine(line);
        }

        return null;
    }

    private static DevcontainerUpResult? TryParseResultLine(string line)
    {
        try
        {
            using var document = JsonDocument.Parse(line);
            var root = document.RootElement;

            var outcome = ReadString(root, "outcome");
            var containerId = ReadString(root, "containerId");

            if (outcome != "success" || containerId is null)
            {
                return null;
            }

            var remoteFolder = ReadString(root, "remoteWorkspaceFolder");

            return new DevcontainerUpResult(containerId, remoteFolder);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? ReadString(JsonElement element, string propertyName)
    {
        var found = element.TryGetProperty(propertyName, out var property);

        if (!found || property.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        return property.GetString();
    }
}
