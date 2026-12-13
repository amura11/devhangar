namespace DevHangar.Core.Workspaces;

/// <param name="IdleStopMinutes">Null inherits the global setting. Zero turns auto-stop off for this workspace.</param>
public record UpdateWorkspaceOptionsCommand(
    string? DisplayName,
    bool AutoStart,
    int? IdleStopMinutes,
    string? GitUserName,
    string? GitUserEmail);
