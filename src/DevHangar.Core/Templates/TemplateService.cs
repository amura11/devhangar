using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;
using DevHangar.Core.Workspaces;

namespace DevHangar.Core.Templates;

public sealed class TemplateService(
    ITemplateStore templates,
    IWorkspaceStore workspaces,
    IConfigStore configStore,
    IDevcontainerCli devcontainer,
    TimeProvider timeProvider) : ITemplateService
{
    public Task<IReadOnlyList<Template>> ListAsync(CancellationToken cancellationToken)
    {
        return templates.ListAsync(cancellationToken);
    }

    public async Task<TemplateView> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var template = await RequireAsync(id, cancellationToken);

        return await ToViewAsync(template, cancellationToken);
    }

    public async Task<TemplateView> CreateAsync(CreateTemplateCommand command, CancellationToken cancellationToken)
    {
        var name = RequireName(command.Name);
        var slug = await ChooseSlugAsync(name, cancellationToken);
        var directory = ConfigPaths.ForTemplate(slug);
        var message = $"template({slug}): create";

        if (command.FromWorkspace is not null)
        {
            var source = await workspaces.RequireAsync(command.FromWorkspace, cancellationToken);
            var sourceDirectory = ConfigPaths.ForWorkspace(source.Slug);

            await configStore.CopyAsync(sourceDirectory, directory, message, cancellationToken);
        }
        else
        {
            await ConfigValidator.EnsureValidAsync(devcontainer, command.Content, cancellationToken);
            await configStore.SaveAsync(directory, command.Content!, message, cancellationToken);
        }

        var now = timeProvider.GetUtcNow();
        var template = new Template
        {
            Slug = slug,
            Name = name,
            Description = command.Description?.Trim() ?? "",
            CreatedAt = now,
            UpdatedAt = now,
        };

        templates.Add(template);
        await templates.SaveAsync(cancellationToken);

        return await ToViewAsync(template, cancellationToken);
    }

    public async Task<TemplateView> UpdateAsync(Guid id, UpdateTemplateCommand command, CancellationToken cancellationToken)
    {
        var template = await RequireAsync(id, cancellationToken);

        template.Name = RequireName(command.Name);
        template.Description = command.Description?.Trim() ?? "";
        template.UpdatedAt = timeProvider.GetUtcNow();

        if (command.Content is not null)
        {
            await ConfigValidator.EnsureValidAsync(devcontainer, command.Content, cancellationToken);

            var directory = ConfigPaths.ForTemplate(template.Slug);
            await configStore.SaveAsync(directory, command.Content, $"template({template.Slug}): update devcontainer.json", cancellationToken);
        }

        await templates.SaveAsync(cancellationToken);

        return await ToViewAsync(template, cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var template = await RequireAsync(id, cancellationToken);

        await configStore.DeleteAsync(ConfigPaths.ForTemplate(template.Slug), $"template({template.Slug}): delete", cancellationToken);

        templates.Remove(template);
        await templates.SaveAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ConfigCommit>> GetHistoryAsync(Guid id, CancellationToken cancellationToken)
    {
        var template = await RequireAsync(id, cancellationToken);

        return await configStore.GetHistoryAsync(ConfigPaths.ForTemplate(template.Slug), cancellationToken);
    }

    public async Task<ConfigVersion> GetVersionAsync(Guid id, string sha, CancellationToken cancellationToken)
    {
        var template = await RequireAsync(id, cancellationToken);

        return await configStore.GetVersionAsync(ConfigPaths.ForTemplate(template.Slug), sha, cancellationToken);
    }

    public async Task RestoreAsync(Guid id, string sha, CancellationToken cancellationToken)
    {
        var template = await RequireAsync(id, cancellationToken);
        var shortSha = sha.Length > 7 ? sha[..7] : sha;
        var message = $"template({template.Slug}): restore devcontainer.json to {shortSha}";

        await configStore.RestoreAsync(ConfigPaths.ForTemplate(template.Slug), sha, message, cancellationToken);
    }

    private async Task<Template> RequireAsync(Guid id, CancellationToken cancellationToken)
    {
        var template = await templates.FindByIdAsync(id, cancellationToken);

        if (template is null)
        {
            throw DevHangarException.NotFound("Template not found.");
        }

        return template;
    }

    private async Task<TemplateView> ToViewAsync(Template template, CancellationToken cancellationToken)
    {
        var content = await configStore.ReadAsync(ConfigPaths.ForTemplate(template.Slug), cancellationToken);

        return new TemplateView(template, content ?? "");
    }

    private static string RequireName(string? name)
    {
        var trimmed = name?.Trim() ?? "";

        if (trimmed.Length == 0)
        {
            throw DevHangarException.Invalid("A template name is required.");
        }

        return trimmed;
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
}
