using System.Collections.ObjectModel;
using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;

namespace DevHangar.Core.Tests.Fakes;

public sealed class FakeTemplateStore : ITemplateStore
{
    public Collection<Template> Items { get; } = [];

    public Task<IReadOnlyList<Template>> ListAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult<IReadOnlyList<Template>>(Items.ToList());
    }

    public Task<Template?> FindByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return Task.FromResult(Items.FirstOrDefault(template => template.Id == id));
    }

    public Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken)
    {
        return Task.FromResult(Items.Any(template => template.Slug == slug));
    }

    public void Add(Template entry)
    {
        Items.Add(entry);
    }

    public void Remove(Template entry)
    {
        Items.Remove(entry);
    }

    public Task SaveAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
