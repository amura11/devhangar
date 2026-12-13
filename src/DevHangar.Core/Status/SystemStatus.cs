namespace DevHangar.Core.Status;

public record SystemStatus(
    string DataDir,
    string? DockerVersion,
    string? DockerError,
    string? SshAgentSocket,
    bool SshAgentAvailable);
