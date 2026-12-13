namespace DevHangar.Core.EnvVars;

/// <summary>
/// What a workspace's container actually gets: the global variables with the workspace's own laid over them.
/// </summary>
public record EffectiveEnvVar(string Name, bool IsSecret, string? Value, EnvVarSource Source);
