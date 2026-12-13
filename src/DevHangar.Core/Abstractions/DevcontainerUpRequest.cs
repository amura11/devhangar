namespace DevHangar.Core.Abstractions;

public record DevcontainerUpRequest(
    Guid WorkspaceId,
    string WorkspaceFolder,
    bool RemoveExistingContainer,
    bool BuildWithoutCache,
    string? ConfigPath = null);
