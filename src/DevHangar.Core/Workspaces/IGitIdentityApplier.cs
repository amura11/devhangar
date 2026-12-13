using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;

namespace DevHangar.Core.Workspaces;

public interface IGitIdentityApplier
{
    /// <summary>
    /// Sets git's user.name and user.email inside the running container: the workspace's own values,
    /// falling back to the global defaults (design §7.3). Problems are logged, never fatal.
    /// </summary>
    Task ApplyAsync(Workspace workspace, string? configPath, ILogSink log, CancellationToken cancellationToken);
}
