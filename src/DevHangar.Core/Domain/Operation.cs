namespace DevHangar.Core.Domain;

public enum OperationKind { Create, Start, Stop, Rebuild, Pull, Delete, RenameRepoFolder }

public enum OperationState { Queued, Running, Succeeded, Failed, Cancelled }

public class Operation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WorkspaceId { get; set; }
    public OperationKind Kind { get; set; }
    public OperationState State { get; set; } = OperationState.Queued;
    public DateTimeOffset QueuedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
    public string LogPath { get; set; } = "";
    public string? Summary { get; set; }

    /// <summary>Why the operation was queued when it was not a user action, e.g. idle auto-stop.</summary>
    public string? Reason { get; set; }

    /// <summary>Operation-specific input, e.g. keepFiles for Delete.</summary>
    public bool KeepFiles { get; set; }

    /// <summary>Rebuild without the Docker build cache.</summary>
    public bool NoCache { get; set; }

    /// <summary>The folder a RenameRepoFolder operation moves the clone to.</summary>
    public string? NewRepoFolder { get; set; }
}
