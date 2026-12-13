namespace DevHangar.Core.Updates;

/// <param name="CanSelfUpdate">False when DevHangar cannot replace itself, with the reason in <paramref name="Reason"/>.</param>
/// <param name="InProgress">True while the updater helper is running.</param>
public record UpdateStatus(
    string Version,
    string? Image,
    bool CanSelfUpdate,
    string? Reason,
    bool InProgress,
    UpdateCheck? LastCheck,
    UpdateOutcome? LastUpdate);
