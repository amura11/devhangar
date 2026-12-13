using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;
using Microsoft.EntityFrameworkCore;

namespace DevHangar.Data;

public sealed class CredentialStore(DevHangarDb db) : ICredentialStore
{
    public async Task<IReadOnlyList<GitCredential>> ListAsync(CancellationToken cancellationToken)
    {
        return await db.Credentials
            .AsNoTracking()
            .OrderBy(credential => credential.Label)
            .ToListAsync(cancellationToken);
    }

    public Task<GitCredential?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        return db.Credentials.FirstOrDefaultAsync(credential => credential.Id == id, cancellationToken);
    }

    public void Add(GitCredential credential)
    {
        db.Credentials.Add(credential);
    }

    public void Remove(GitCredential credential)
    {
        db.Credentials.Remove(credential);
    }

    public async Task SaveAsync(CancellationToken cancellationToken)
    {
        await db.SaveChangesAsync(cancellationToken);
    }
}
