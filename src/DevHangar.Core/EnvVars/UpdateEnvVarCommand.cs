namespace DevHangar.Core.EnvVars;

/// <param name="Value">Null keeps the current value, which is how a secret is edited without being shown.</param>
public record UpdateEnvVarCommand(string? Value, bool IsSecret);
