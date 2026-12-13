namespace DevHangar.Core.EnvVars;

public record SaveEnvVarCommand(string Name, string? Value, bool IsSecret);
