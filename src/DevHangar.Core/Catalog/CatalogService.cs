using System.Text.Json;
using System.Text.RegularExpressions;
using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;
using DevHangar.Core.Workspaces;

namespace DevHangar.Core.Catalog;

public sealed partial class CatalogService(
    ICatalogSource source,
    IDevcontainerCli devcontainer,
    IConfigStore configStore,
    ITemplateStore templates,
    TimeProvider timeProvider) : ICatalogService
{
    public async Task<IReadOnlyList<CatalogItem>> ListFeaturesAsync(CancellationToken cancellationToken)
    {
        return await ReadItemsAsync("features", cancellationToken);
    }

    public async Task<IReadOnlyList<CatalogItem>> ListTemplatesAsync(CancellationToken cancellationToken)
    {
        return await ReadItemsAsync("templates", cancellationToken);
    }

    public async Task<Template> ImportTemplateAsync(string catalogTemplateId, string? optionsJson, CancellationToken cancellationToken)
    {
        if (!CatalogId().IsMatch(catalogTemplateId))
        {
            throw DevHangarException.Invalid("That is not a valid template id.");
        }

        var catalog = await ListTemplatesAsync(cancellationToken);
        var item = catalog.FirstOrDefault(entry => entry.Id == catalogTemplateId);

        if (item is null)
        {
            throw DevHangarException.NotFound("That template is not in the official index.");
        }

        var slug = await ChooseSlugAsync(item.Name, cancellationToken);
        var folder = await DownloadAsync(item, optionsJson, cancellationToken);

        try
        {
            await configStore.ImportDirectoryAsync(folder.Directory, ConfigPaths.ForTemplate(slug), $"template({slug}): import {item.Id}", cancellationToken);
        }
        finally
        {
            Directory.Delete(folder.Scratch, recursive: true);
        }

        var now = timeProvider.GetUtcNow();
        var template = new Template
        {
            Slug = slug,
            Name = item.Name,
            Description = item.Description,
            Source = TemplateSource.Official,
            CreatedAt = now,
            UpdatedAt = now,
        };

        templates.Add(template);
        await templates.SaveAsync(cancellationToken);

        return template;
    }

    private async Task<(string Directory, string Scratch)> DownloadAsync(CatalogItem item, string? optionsJson, CancellationToken cancellationToken)
    {
        var options = string.IsNullOrWhiteSpace(optionsJson) ? "{}" : optionsJson;
        var directory = await devcontainer.ApplyTemplateAsync($"{item.Id}:{item.Version}", options, NullLogSink.Instance, cancellationToken);
        var scratch = Path.GetDirectoryName(directory)!;

        return (directory, scratch);
    }

    private async Task<IReadOnlyList<CatalogItem>> ReadItemsAsync(string section, CancellationToken cancellationToken)
    {
        var json = await source.GetIndexJsonAsync(cancellationToken);
        using var document = JsonDocument.Parse(json);
        var items = new List<CatalogItem>();

        foreach (var collection in document.RootElement.GetProperty("collections").EnumerateArray())
        {
            if (!collection.TryGetProperty(section, out var entries))
            {
                continue;
            }

            foreach (var entry in entries.EnumerateArray())
            {
                items.Add(ToItem(entry));
            }
        }

        return items.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static CatalogItem ToItem(JsonElement entry)
    {
        var options = entry.TryGetProperty("options", out var optionsElement) ? optionsElement.GetRawText() : null;

        return new CatalogItem(
            ReadString(entry, "id") ?? "",
            ReadString(entry, "version") ?? "latest",
            ReadString(entry, "name") ?? ReadString(entry, "id") ?? "",
            ReadString(entry, "description") ?? "",
            ReadString(entry, "documentationURL"),
            options);
    }

    private static string? ReadString(JsonElement element, string name)
    {
        var found = element.TryGetProperty(name, out var property);

        return found && property.ValueKind == JsonValueKind.String ? property.GetString() : null;
    }

    private async Task<string> ChooseSlugAsync(string name, CancellationToken cancellationToken)
    {
        var baseSlug = SlugGenerator.Normalize(name);
        var candidate = baseSlug;
        var number = 2;

        while (await templates.SlugExistsAsync(candidate, cancellationToken))
        {
            candidate = $"{baseSlug}-{number}";
            number++;
        }

        return candidate;
    }

    [GeneratedRegex(@"^[a-z0-9][a-z0-9./_\-]*$")]
    private static partial Regex CatalogId();
}
