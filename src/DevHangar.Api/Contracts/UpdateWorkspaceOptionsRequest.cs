namespace DevHangar.Api.Contracts;

public record UpdateWorkspaceOptionsRequest(string? DisplayName, bool AutoStart, int? IdleStopMinutes, string? GitUserName, string? GitUserEmail);
