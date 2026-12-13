namespace DevHangar.Core.Abstractions;

public record GitStatus(string? Branch, bool IsDirty, int Ahead, int Behind, bool HasUpstream);
