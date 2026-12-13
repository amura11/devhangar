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

    public string? ReadRepoConfig(string workspaceFolder)
    {
        foreach (var relativePath in RepoConfigPaths)
        {
            var fullPath = Path.Combine(workspaceFolder, relativePath);

            if (File.Exists(fullPath))
            {
                return File.ReadAllText(fullPath);
            }
        }

        return null;
    }

    public async Task<ConfigValidation> ValidateConfigAsync(string content, CancellationToken cancellationToken)
    {
        var scratch = Path.Combine(Path.GetTempPath(), $"devhangar-validate-{Guid.NewGuid():N}");
        Directory.CreateDirectory(scratch);

        try
        {
            var configPath = Path.Combine(scratch, "devcontainer.json");
            await File.WriteAllTextAsync(configPath, content, cancellationToken);

            var arguments = new List<string> { "read-configuration", "--workspace-folder", scratch, "--config", configPath };
            var sink = new StringLogSink();
            var result = await processRunner.RunAsync(new ProcessRequest(options.DevcontainerCli, arguments, scratch), sink, cancellationToken);

            return new ConfigValidation(result.ExitCode == 0, result.ExitCode == 0 ? null : LastMeaningfulLine(sink.ToString()));
        }
        finally
        {
            Directory.Delete(scratch, recursive: true);
        }
    }

    private static string LastMeaningfulLine(string output)
    {
        var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return lines.Length == 0 ? "The configuration is not valid." : lines[^1];
    }

    public async Task ExecAsync(DevcontainerExecRequest request, ILogSink log, CancellationToken cancellationToken)
    {
        var arguments = new List<string>
        {
            "exec",
            "--workspace-folder",
            request.WorkspaceFolder,
            "--id-label",
            $"{Labels.Workspace}={request.WorkspaceId}",
            "--id-label",
            $"{Labels.Managed}=true",
        };

        if (request.ConfigPath is not null)
        {
            arguments.Add("--config");
            arguments.Add(request.ConfigPath);
        }

        arguments.AddRange(request.Command);

        var result = await processRunner.RunAsync(new ProcessRequest(options.DevcontainerCli, arguments, request.WorkspaceFolder), log, cancellationToken);

        if (result.ExitCode != 0)
        {
            throw new DevHangarException($"The command exited with code {result.ExitCode}.");
        }
    }

    public async Task<string> ApplyTemplateAsync(string templateId, string optionsJson, ILogSink log, CancellationToken cancellationToken)
    {
        var scratch = Path.Combine(Path.GetTempPath(), $"devhangar-template-{Guid.NewGuid():N}");
        Directory.CreateDirectory(scratch);

        var arguments = new List<string>
        {
            "templates", "apply",
            "--workspace-folder", scratch,
            "--template-id", templateId,
            "--template-args", optionsJson,
        };

        var result = await processRunner.RunAsync(new ProcessRequest(options.DevcontainerCli, arguments, scratch), log, cancellationToken);

        if (result.ExitCode != 0)
        {
            Directory.Delete(scratch, recursive: true);

            throw new DevHangarException($"Could not download the template (exit code {result.ExitCode}).");
        }

        return Path.Combine(scratch, ".devcontainer");
    }

    public async Task<DevcontainerUpResult> UpAsync(DevcontainerUpRequest request, ILogSink log, CancellationToken cancellationToken)
    {
        var secretsFile = await WriteSecretsFileAsync(request.Environment, cancellationToken);

        try
        {
            var processRequest = new ProcessRequest(
                options.DevcontainerCli,
                BuildUpArguments(request, secretsFile),
                request.WorkspaceFolder);

            var processResult = await processRunner.RunAsync(processRequest, log, cancellationToken);
            var upResult = ParseUpResult(processResult.Stdout);

            if (processResult.ExitCode != 0 || upResult is null)
            {
                throw new DevHangarException($"devcontainer up failed (exit code {processResult.ExitCode}).");
            }

            return upResult;
        }
        finally
        {
            DeleteQuietly(secretsFile);
        }
    }

    /// <summary>
    /// The CLI reads variables for lifecycle commands (postCreateCommand and friends) from a file, which keeps values
    /// out of the command line. The file is private to this user and removed as soon as the CLI is done.
    /// </summary>
    private async Task<string?> WriteSecretsFileAsync(IReadOnlyDictionary<string, string>? environment, CancellationToken cancellationToken)
    {
        if (environment is null || environment.Count == 0)
        {
            return null;
        }

        var directory = Path.Combine(options.DataDir, "tmp");
        Directory.CreateDirectory(directory);

        var path = Path.Combine(directory, $"env-{Guid.NewGuid():N}.json");

        await using var stream = new FileStream(path, CreatePrivateFileOptions());
        await JsonSerializer.SerializeAsync(stream, environment, cancellationToken: cancellationToken);

        return path;
    }

    private static FileStreamOptions CreatePrivateFileOptions()
    {
        var fileOptions = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };

        if (!OperatingSystem.IsWindows())
        {
            fileOptions.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }

        return fileOptions;
    }

    private static void DeleteQuietly(string? path)
    {
        if (path is not null && File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private static List<string> BuildUpArguments(DevcontainerUpRequest request, string? secretsFile)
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

        if (request.ConfigPath is not null)
        {
            arguments.Add("--config");
            arguments.Add(request.ConfigPath);
        }

        if (secretsFile is not null)
        {
            arguments.Add("--secrets-file");
            arguments.Add(secretsFile);
        }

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
