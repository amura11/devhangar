using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;

namespace DevHangar.Core.EnvVars;

public interface IEnvironmentApplier
{
    /// <summary>
    /// Writes the workspace's variables into the running container so login shells (VS Code, SSH) see them, or removes
    /// the file when there are none. Problems are logged, never fatal.
    /// </summary>
    Task ApplyAsync(Workspace workspace, string containerId, ILogSink log, CancellationToken cancellationToken);
}
