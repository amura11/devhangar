namespace DevHangar.Core.Domain;

/// <summary>
/// A variable passed into workspace containers. Global when <see cref="WorkspaceId"/> is null, otherwise it belongs
/// to one workspace and overrides a global variable of the same name.
/// </summary>
public class EnvironmentVariable
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid? WorkspaceId { get; set; }

    public string Name { get; set; } = "";

    /// <summary>The value as typed, or, for a secret, the value encrypted with Data Protection. Secrets are never sent back to the UI.</summary>
    public string Value { get; set; } = "";

    public bool IsSecret { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
