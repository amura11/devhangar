namespace DevHangar.Core.Domain;

public enum WorkspaceStatus { Creating, Cloning, Building, Running, Stopped, Error, Deleting }

public enum ConfigSource { Repo, Detached }

public class Workspace
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Slug { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string RepoUrl { get; set; } = "";
    public string? Branch { get; set; }
    public ConfigSource ConfigSource { get; set; } = ConfigSource.Repo;

    // Docker ids are for convenience; matching is always by label (design §5.4).
    public string? ContainerId { get; set; }
    public string? ContainerName { get; set; }
    /// <summary>Folder inside the container (from `devcontainer up`), used to build the VS Code URI.</summary>
    public string? RemoteWorkspaceFolder { get; set; }

    public WorkspaceStatus Status { get; set; } = WorkspaceStatus.Creating;
    public string? StatusMessage { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? LastStartedAt { get; set; }
    public Guid? LastOperationId { get; set; }
}
