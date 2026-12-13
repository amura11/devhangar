using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;

namespace DevHangar.Core.Templates;

public interface ITemplateService
{
    Task<IReadOnlyList<Template>> ListAsync(CancellationToken cancellationToken);

    Task<TemplateView> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<TemplateView> CreateAsync(CreateTemplateCommand command, CancellationToken cancellationToken);

    Task<TemplateView> UpdateAsync(Guid id, UpdateTemplateCommand command, CancellationToken cancellationToken);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<ConfigCommit>> GetHistoryAsync(Guid id, CancellationToken cancellationToken);

    Task<ConfigVersion> GetVersionAsync(Guid id, string sha, CancellationToken cancellationToken);

    Task RestoreAsync(Guid id, string sha, CancellationToken cancellationToken);
}
