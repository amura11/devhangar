namespace DevHangar.Core.Catalog;

/// <param name="OptionsJson">The option definitions as JSON, for building a form. Null when there are none.</param>
public record CatalogItem(string Id, string Version, string Name, string Description, string? DocumentationUrl, string? OptionsJson);
