namespace DevHangar.Core.EnvVars;

public interface IEnvironmentResolver
{
    /// <summary>
    /// The variables a workspace's container gets, secrets decrypted. Treat the result as sensitive.
    /// </summary>
    Task<IReadOnlyDictionary<string, string>> ResolveAsync(Guid workspaceId, CancellationToken cancellationToken);
}
