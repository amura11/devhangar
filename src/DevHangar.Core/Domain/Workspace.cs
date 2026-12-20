namespace DevHangar.Core.Domain;

public enum WorkspaceStatus { Creating, Cloning, NeedsConfig, Building, Running, Stopped, Error, Deleting }

public enum ConfigSource { Repo, Detached }

public class Workspace
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Slug { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string RepoUrl { get; set; } = "";
    public string? Branch { get; set; }

    /// <summary>The folder under the workspace directory that holds the clone (design §5.3).</summary>
    public string RepoFolder { get; set; } = "";

    /// <summary>The stored credential used for HTTPS clones and pulls. Null means the SSH agent or no auth.</summary>
    public Guid? CredentialId { get; set; }

    /// <summary>Start this workspace when DevHangar starts (design §4.1 option).</summary>
    public bool AutoStart { get; set; }

    /// <summary>Null inherits the global idle setting. Zero means never auto-stop (design §8).</summary>
    public int? IdleStopMinutes { get; set; }

    /// <summary>Overrides the global git identity for this workspace (design §7.3).</summary>
    public string? GitUserName { get; set; }

    public string? GitUserEmail { get; set; }

    public ConfigSource ConfigSource { get; set; } = ConfigSource.Repo;

    /// <summary>Copy the Detached Config into the repo (git-excluded) so VS Code can rebuild it directly (design §6.2).</summary>
    public bool MaterializeDetached { get; set; }

    /// <summary>The Template this workspace's Detached Config started from. Informational only.</summary>
    public Guid? TemplateId { get; set; }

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
