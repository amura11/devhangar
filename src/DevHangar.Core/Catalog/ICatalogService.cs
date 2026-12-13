using DevHangar.Core.Domain;

namespace DevHangar.Core.Catalog;

public interface ICatalogService
{
    Task<IReadOnlyList<CatalogItem>> ListFeaturesAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<CatalogItem>> ListTemplatesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Downloads an official Template with the devcontainer CLI and saves it as one of our Templates (design §6.3).
    /// </summary>
    Task<Template> ImportTemplateAsync(string catalogTemplateId, string? optionsJson, CancellationToken cancellationToken);
}
