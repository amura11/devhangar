namespace DevHangar.Core.EnvVars;

public interface IEnvironmentVariableService
{
    /// <summary>
    /// The variables of one scope. A null workspace means the global ones.
    /// </summary>
    Task<IReadOnlyList<EnvVarView>> ListAsync(string? workspace, CancellationToken cancellationToken);

    Task<EnvVarView> CreateAsync(string? workspace, SaveEnvVarCommand command, CancellationToken cancellationToken);

    Task<EnvVarView> UpdateAsync(Guid id, UpdateEnvVarCommand command, CancellationToken cancellationToken);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<EffectiveEnvVar>> GetEffectiveAsync(string workspace, CancellationToken cancellationToken);

    /// <summary>
    /// Pushes the variables into the workspace's running container now, instead of at its next start.
    /// </summary>
    Task ApplyToRunningAsync(string workspace, CancellationToken cancellationToken);
}
