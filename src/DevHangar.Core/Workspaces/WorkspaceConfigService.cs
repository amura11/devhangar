using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;

namespace DevHangar.Core.Workspaces;

public sealed class WorkspaceConfigService(
    IWorkspaceStore workspaces,
    ITemplateStore templates,
    IConfigStore configStore,
    IDevcontainerCli devcontainer,
    IWorkspaceFileSystem fileSystem) : IWorkspaceConfigService
{
    public async Task<WorkspaceConfigView> GetAsync(string idOrSlug, CancellationToken cancellationToken)
    {
        var workspace = await workspaces.RequireAsync(idOrSlug, cancellationToken);

        var detached = await configStore.ReadAsync(ConfigPaths.ForWorkspace(workspace.Slug), cancellationToken);
        var repoDirectory = fileSystem.GetRepoDirectory(workspace.Slug);
        var repoContent = devcontainer.ReadRepoConfig(repoDirectory);

        return new WorkspaceConfigView(
            workspace.ConfigSource,
            detached,
            repoContent,
            workspace.MaterializeDetached,
            workspace.TemplateId);
    }

    public async Task SaveAsync(string idOrSlug, string content, CancellationToken cancellationToken)
    {
        var workspace = await workspaces.RequireAsync(idOrSlug, cancellationToken);

        if (workspace.ConfigSource != ConfigSource.Detached)
        {
            throw DevHangarException.Conflict("Only a Detached Config can be edited. Switch the config source first.");
        }

        await ConfigValidator.EnsureValidAsync(devcontainer, content, cancellationToken);

        var directory = ConfigPaths.ForWorkspace(workspace.Slug);
        await configStore.SaveAsync(directory, content, $"workspace({workspace.Slug}): update devcontainer.json", cancellationToken);
    }

    public async Task SetSourceAsync(string idOrSlug, SetConfigSourceCommand command, CancellationToken cancellationToken)
    {
        var workspace = await workspaces.RequireAsync(idOrSlug, cancellationToken);

        if (command.Source == ConfigSource.Repo)
        {
            SwitchToRepo(workspace);
        }
        else
        {
            await SwitchToDetachedAsync(workspace, command, cancellationToken);
        }

        await workspaces.SaveAsync(cancellationToken);
    }

    public async Task SetMaterializeAsync(string idOrSlug, bool materialize, CancellationToken cancellationToken)
    {
        var workspace = await workspaces.RequireAsync(idOrSlug, cancellationToken);

        workspace.MaterializeDetached = materialize;

        await workspaces.SaveAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ConfigCommit>> GetHistoryAsync(string idOrSlug, CancellationToken cancellationToken)
    {
        var workspace = await workspaces.RequireAsync(idOrSlug, cancellationToken);

        return await configStore.GetHistoryAsync(ConfigPaths.ForWorkspace(workspace.Slug), cancellationToken);
    }

    public async Task<ConfigVersion> GetVersionAsync(string idOrSlug, string sha, CancellationToken cancellationToken)
    {
        var workspace = await workspaces.RequireAsync(idOrSlug, cancellationToken);

        return await configStore.GetVersionAsync(ConfigPaths.ForWorkspace(workspace.Slug), sha, cancellationToken);
    }

    public async Task RestoreAsync(string idOrSlug, string sha, CancellationToken cancellationToken)
    {
        var workspace = await workspaces.RequireAsync(idOrSlug, cancellationToken);
        var shortSha = sha.Length > 7 ? sha[..7] : sha;
        var message = $"workspace({workspace.Slug}): restore devcontainer.json to {shortSha}";

        await configStore.RestoreAsync(ConfigPaths.ForWorkspace(workspace.Slug), sha, message, cancellationToken);
    }

    private void SwitchToRepo(Workspace workspace)
    {
        var repoDirectory = fileSystem.GetRepoDirectory(workspace.Slug);

        if (!devcontainer.HasRepoConfig(repoDirectory))
        {
            throw DevHangarException.Invalid("The repo has no devcontainer config to switch to.");
        }

        workspace.ConfigSource = ConfigSource.Repo;
    }

    private async Task SwitchToDetachedAsync(Workspace workspace, SetConfigSourceCommand command, CancellationToken cancellationToken)
    {
        var directory = ConfigPaths.ForWorkspace(workspace.Slug);
        var prefix = $"workspace({workspace.Slug})";

        if (command.TemplateId is not null)
        {
            var template = await RequireTemplateAsync(command.TemplateId.Value, cancellationToken);
            var message = $"{prefix}: create from template {template.Slug}";

            await configStore.CopyAsync(ConfigPaths.ForTemplate(template.Slug), directory, message, cancellationToken);
            workspace.TemplateId = template.Id;
        }
        else if (command.CopyFromRepo)
        {
            var repoContent = devcontainer.ReadRepoConfig(fileSystem.GetRepoDirectory(workspace.Slug));

            await ConfigValidator.EnsureValidAsync(devcontainer, repoContent, cancellationToken);
            await configStore.SaveAsync(directory, repoContent!, $"{prefix}: fork repo devcontainer.json", cancellationToken);
        }
        else if (command.Content is not null)
        {
            await ConfigValidator.EnsureValidAsync(devcontainer, command.Content, cancellationToken);
            await configStore.SaveAsync(directory, command.Content, $"{prefix}: create devcontainer.json", cancellationToken);
        }
        else
        {
            var existing = await configStore.ReadAsync(directory, cancellationToken);

            if (existing is null)
            {
                throw DevHangarException.Invalid("Choose a template, copy the repo config, or provide a config.");
            }
        }

        workspace.ConfigSource = ConfigSource.Detached;
    }

    private async Task<Template> RequireTemplateAsync(Guid id, CancellationToken cancellationToken)
    {
        var template = await templates.FindByIdAsync(id, cancellationToken);

        if (template is null)
        {
            throw DevHangarException.NotFound("Template not found.");
        }

        return template;
    }
}
