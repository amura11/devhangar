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
}
