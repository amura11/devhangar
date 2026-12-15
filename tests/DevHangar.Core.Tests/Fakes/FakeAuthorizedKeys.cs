using System.Collections.ObjectModel;
using DevHangar.Core.Ssh;

namespace DevHangar.Core.Tests.Fakes;

public sealed class FakeAuthorizedKeys : IAuthorizedKeys
{
    public Collection<AuthorizedKey> Keys { get; } = [];

    public Task<IReadOnlyList<AuthorizedKey>> ListAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult<IReadOnlyList<AuthorizedKey>>(Keys.ToList());
    }

    public Task AddAsync(AuthorizedKey key, CancellationToken cancellationToken)
    {
        Keys.Add(key);

        return Task.CompletedTask;
    }

    public Task<bool> RemoveAsync(string id, CancellationToken cancellationToken)
    {
        var match = Keys.FirstOrDefault(key => key.Id == id);

        if (match is null)
        {
            return Task.FromResult(false);
        }

        Keys.Remove(match);

        return Task.FromResult(true);
    }
}
