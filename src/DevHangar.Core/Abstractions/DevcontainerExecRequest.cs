namespace DevHangar.Core.Abstractions;

public record DevcontainerExecRequest(Guid WorkspaceId, string WorkspaceFolder, string? ConfigPath, IReadOnlyList<string> Command);
