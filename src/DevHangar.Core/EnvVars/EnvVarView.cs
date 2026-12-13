namespace DevHangar.Core.EnvVars;

/// <param name="Value">Null for a secret: its value is never sent back, only that one is set.</param>
public record EnvVarView(Guid Id, string Name, bool IsSecret, string? Value);
