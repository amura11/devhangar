using System.Collections.ObjectModel;
using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Tests.Fakes;

public sealed class FakeWorkspaceFileSystem : IWorkspaceFileSystem
{
    public bool Cloned { get; set; }

    public Collection<string> DeletedWorkspaces { get; } = [];

    public string GetRepoDirectory(string slug)
    {
        return $"/data/workspaces/{slug}/repo";
    }

    public bool IsCloned(string slug)
    {
        return Cloned;
    }

    public void PrepareForClone(string slug)
    {
    }

    public void DeleteWorkspace(string slug)
    {
        DeletedWorkspaces.Add(slug);
    }

    public Collection<string> Materialized { get; } = [];

    public void MaterializeConfig(string slug, string sourceDirectory)
    {
        Materialized.Add(slug);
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
