using System.Collections.ObjectModel;
using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;

namespace DevHangar.Core.Tests.Fakes;

public sealed class FakeWorkspaceFileSystem : IWorkspaceFileSystem
{
    public bool Cloned { get; set; }

    public Collection<string> DeletedWorkspaces { get; } = [];

    public string GetRepoDirectory(Workspace workspace)
    {
        return $"/data/workspaces/{workspace.Slug}/{workspace.RepoFolder}";
    }

    public bool IsCloned(Workspace workspace)
    {
        return Cloned;
    }

    public void PrepareForClone(Workspace workspace)
    {
    }

    public Collection<string> MovedTo { get; } = [];

    public void MoveRepoFolder(Workspace workspace, string newRepoFolder)
    {
        MovedTo.Add(newRepoFolder);
    }

    public void DeleteWorkspace(string slug)
    {
        DeletedWorkspaces.Add(slug);
    }

    public Collection<string> Materialized { get; } = [];

    public void MaterializeConfig(Workspace workspace, string sourceDirectory)
    {
        Materialized.Add(workspace.Slug);
    }

    public string GetOperationLogPath(string slug, Guid operationId, DateTimeOffset queuedAt, string kind)
    {
        return $"/data/workspaces/{slug}/ops/{operationId}.log";
    }

    public ILogWriter OpenLog(string logPath)
    {
        return new FakeLogWriter();
    }

    public string ReadLog(string logPath)
    {
        return "";
    }

    private sealed class FakeLogWriter : ILogWriter
    {
        public void Write(LogLine line)
        {
        }

        public void Dispose()
        {
        }
    }
}
