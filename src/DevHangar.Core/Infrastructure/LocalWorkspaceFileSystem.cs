using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;

namespace DevHangar.Core.Infrastructure;

public sealed class LocalWorkspaceFileSystem(DevHangarOptions options) : IWorkspaceFileSystem
{
    public string GetRepoDirectory(Workspace workspace)
    {
        return Path.Combine(GetWorkspaceDirectory(workspace.Slug), workspace.RepoFolder);
    }

    public bool IsCloned(Workspace workspace)
    {
        var gitDirectory = Path.Combine(GetRepoDirectory(workspace), ".git");

        return Directory.Exists(gitDirectory);
    }

    public void PrepareForClone(Workspace workspace)
    {
        Directory.CreateDirectory(GetWorkspaceDirectory(workspace.Slug));

        var repoDirectory = GetRepoDirectory(workspace);

        if (Directory.Exists(repoDirectory))
        {
            Directory.Delete(repoDirectory, recursive: true);
        }
    }

    public void MoveRepoFolder(Workspace workspace, string newRepoFolder)
    {
        var source = GetRepoDirectory(workspace);
        var target = Path.Combine(GetWorkspaceDirectory(workspace.Slug), newRepoFolder);

        if (!Directory.Exists(source))
        {
            return;
        }

        // Directory.Exists is case-insensitive on some hosts, so a case-only rename would look like a collision.
        var isCaseOnlyRename = string.Equals(source, target, StringComparison.OrdinalIgnoreCase);

        if (Directory.Exists(target) && !isCaseOnlyRename)
        {
            throw DevHangarException.Conflict($"{target} already exists. Move or delete it, then try again.");
        }

        Directory.Move(source, target);
    }

    public void DeleteWorkspace(string slug)
    {
        var directory = GetWorkspaceDirectory(slug);

        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    public void MaterializeConfig(Workspace workspace, string sourceDirectory)
    {
        var repoDirectory = GetRepoDirectory(workspace);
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
