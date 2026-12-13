using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;
using Microsoft.EntityFrameworkCore;

namespace DevHangar.Data;

public sealed class TemplateStore(DevHangarDb db) : ITemplateStore
{
    public async Task<IReadOnlyList<Template>> ListAsync(CancellationToken cancellationToken)
    {
        return await db.Templates
            .AsNoTracking()
            .OrderBy(template => template.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<Template?> FindByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return db.Templates.FirstOrDefaultAsync(template => template.Id == id, cancellationToken);
    }

    public Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken)
    {
        return db.Templates.AnyAsync(template => template.Slug == slug, cancellationToken);
    }

    public void Add(Template entry)
    {
        db.Templates.Add(entry);
    }

    public void Remove(Template entry)
    {
        db.Templates.Remove(entry);
    }

    public async Task SaveAsync(CancellationToken cancellationToken)
    {
        await db.SaveChangesAsync(cancellationToken);
    }
}
