namespace DevHangar.Core.Ssh;

/// <summary>
/// The public keys that may log in to the built-in SSH server.
/// </summary>
public interface IAuthorizedKeys
{
    Task<IReadOnlyList<AuthorizedKey>> ListAsync(CancellationToken cancellationToken);

    Task AddAsync(AuthorizedKey key, CancellationToken cancellationToken);

    /// <summary>Returns false when there is no key with that id.</summary>
    Task<bool> RemoveAsync(string id, CancellationToken cancellationToken);
}
