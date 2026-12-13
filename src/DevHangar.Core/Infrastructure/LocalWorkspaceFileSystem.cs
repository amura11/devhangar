using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Infrastructure;

public sealed class LocalWorkspaceFileSystem(DevHangarOptions options) : IWorkspaceFileSystem
{
    public string GetRepoDirectory(string slug)
    {
        return Path.Combine(GetWorkspaceDirectory(slug), "repo");
    }

    public bool IsCloned(string slug)
    {
        var gitDirectory = Path.Combine(GetRepoDirectory(slug), ".git");

        return Directory.Exists(gitDirectory);
    }

    public void PrepareForClone(string slug)
    {
        Directory.CreateDirectory(GetWorkspaceDirectory(slug));

        var repoDirectory = GetRepoDirectory(slug);

        if (Directory.Exists(repoDirectory))
        {
            Directory.Delete(repoDirectory, recursive: true);
        }
    }

    public void DeleteWorkspace(string slug)
    {
        var directory = GetWorkspaceDirectory(slug);

        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    public void MaterializeConfig(string slug, string sourceDirectory)
    {
        var repoDirectory = GetRepoDirectory(slug);
        var target = Path.Combine(repoDirectory, ".devcontainer");

        if (Directory.Exists(target))
        {
            Directory.Delete(target, recursive: true);
        }

        CopyDirectory(sourceDirectory, target);
        ExcludeLocally(repoDirectory, ".devcontainer/");
    }

    public string GetOperationLogPath(string slug, Guid operationId, DateTimeOffset queuedAt, string kind)
    {
        var fileName = $"{queuedAt:yyyyMMddHHmmss}-{kind.ToLowerInvariant()}-{operationId:N}.log";

        return Path.Combine(GetWorkspaceDirectory(slug), "ops", fileName);
    }

    public ILogWriter OpenLog(string logPath)
    {
        var directory = Path.GetDirectoryName(logPath);
        Directory.CreateDirectory(directory!);

        return new FileLogWriter(logPath);
    }

    public string ReadLog(string logPath)
    {
        if (!File.Exists(logPath))
        {
            return "";
        }

        using var stream = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(stream);

        return reader.ReadToEnd();
    }

    private string GetWorkspaceDirectory(string slug)
    {
        return Path.Combine(options.DataDir, "workspaces", slug);
    }

    private static void CopyDirectory(string source, string target)
    {
        Directory.CreateDirectory(target);

        foreach (var file in Directory.GetFiles(source))
        {
            File.Copy(file, Path.Combine(target, Path.GetFileName(file)), overwrite: true);
        }

        foreach (var subdirectory in Directory.GetDirectories(source))
        {
            CopyDirectory(subdirectory, Path.Combine(target, Path.GetFileName(subdirectory)));
        }
    }

    private static void ExcludeLocally(string repoDirectory, string pattern)
    {
        var excludePath = Path.Combine(repoDirectory, ".git", "info", "exclude");
        Directory.CreateDirectory(Path.GetDirectoryName(excludePath)!);

        var existing = File.Exists(excludePath) ? File.ReadAllLines(excludePath) : [];

        if (existing.Contains(pattern))
        {
            return;
        }

        File.AppendAllText(excludePath, $"{pattern}\n");
    }
}
