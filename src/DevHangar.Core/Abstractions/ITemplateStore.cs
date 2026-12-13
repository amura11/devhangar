using DevHangar.Core.Domain;

namespace DevHangar.Core.Abstractions;

public interface ITemplateStore
{
    Task<IReadOnlyList<Template>> ListAsync(CancellationToken cancellationToken);

    Task<Template?> FindByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken);

    void Add(Template entry);

    void Remove(Template entry);

    Task SaveAsync(CancellationToken cancellationToken);
}
