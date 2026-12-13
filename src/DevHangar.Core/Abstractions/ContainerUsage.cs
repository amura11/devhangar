namespace DevHangar.Core.Abstractions;

/// <param name="RunningExecs">
/// Exec sessions that are running now. VS Code's attach, `docker exec` shells and the browser terminal all count (design §5.5).
/// </param>
public record ContainerUsage(double CpuPercent, long MemoryBytes, long MemoryLimitBytes, int RunningExecs);
