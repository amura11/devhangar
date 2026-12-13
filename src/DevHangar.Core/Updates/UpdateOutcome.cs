namespace DevHangar.Core.Updates;

/// <summary>
/// What the updater helper reported the last time it ran: Succeeded, UpToDate, RolledBack or Failed.
/// </summary>
public record UpdateOutcome(string State, string Message, string Image, DateTimeOffset FinishedAt);
