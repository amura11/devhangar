using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;
using DevHangar.Core.Git;
using DevHangar.Core.Ssh;

namespace DevHangar.Core.Workspaces;

public sealed class WorkspaceService(
    IWorkspaceStore workspaces,
    ITemplateStore templates,
    ICredentialStore credentials,
    IHostKeyService hostKeys,
    IConfigStore configStore,
    IDevcontainerCli devcontainer,
    IOperationStore operations,
    ISettingsStore settings,
    IWorkspaceFileSystem fileSystem,
    IOperationScheduler scheduler,
    DevHangarOptions options,
    TimeProvider timeProvider) : IWorkspaceService
{
    public async Task<IReadOnlyList<WorkspaceView>> ListAsync(CancellationToken cancellationToken)
    {
        var all = await workspaces.ListAsync(cancellationToken);

        return all.Select(ToView).ToList();
    }

    public async Task<WorkspaceView> GetAsync(string idOrSlug, CancellationToken cancellationToken)
    {
        var workspace = await workspaces.RequireAsync(idOrSlug, cancellationToken);

        return ToView(workspace);
    }

    public async Task<CreatedWorkspace> CreateAsync(CreateWorkspaceCommand command, CancellationToken cancellationToken)
    {
        var repoUrl = ValidateRepoUrl(command.RepoUrl);
        var branch = ValidateBranch(command.Branch);
        var repoFolder = ChooseRepoFolder(command.RepoFolder, repoUrl);
        await EnsureCredentialExistsAsync(command.CredentialId, cancellationToken);
        await EnsureHostIsTrustedAsync(repoUrl, cancellationToken);

        var slug = await ChooseSlugAsync(command, repoUrl, cancellationToken);
        var displayName = string.IsNullOrWhiteSpace(command.Name) ? slug : command.Name.Trim();

        var workspace = new Workspace
        {
            Slug = slug,
            DisplayName = displayName,
            RepoUrl = repoUrl,
            Branch = branch,
            RepoFolder = repoFolder,
            CredentialId = command.CredentialId,
            CreatedAt = timeProvider.GetUtcNow(),
        };

        await ApplyTemplateAsync(workspace, command.TemplateId, cancellationToken);

        var operation = CreateOperation(workspace, OperationKind.Create);

        workspaces.Add(workspace);
        operations.Add(operation);
        await workspaces.SaveAsync(cancellationToken);

        scheduler.Enqueue(operation.Id);

        return new CreatedWorkspace(workspace, operation);
    }

    public async Task<Operation> QueueActionAsync(string idOrSlug, WorkspaceAction action, CancellationToken cancellationToken, string? reason = null)
    {
        var workspace = await workspaces.RequireAsync(idOrSlug, cancellationToken);

        if (workspace.Status == WorkspaceStatus.Deleting)
        {
            throw DevHangarException.Conflict("The workspace is being deleted.");
        }

        var kinds = KindsFor(action);
        var queued = kinds.Select(kind => CreateOperation(workspace, kind)).ToList();

        foreach (var operation in queued)
        {
            operation.Reason = reason;
        }

        if (action == WorkspaceAction.RebuildNoCache)
        {
            queued[0].NoCache = true;
        }

        foreach (var operation in queued)
        {
            operations.Add(operation);
        }

        await operations.SaveAsync(cancellationToken);

        foreach (var operation in queued)
        {
            scheduler.Enqueue(operation.Id);
        }

        return queued[^1];
    }

    public async Task<Operation> QueueDeleteAsync(string idOrSlug, bool keepFiles, CancellationToken cancellationToken)
    {
        var workspace = await workspaces.RequireAsync(idOrSlug, cancellationToken);
        var operation = CreateOperation(workspace, OperationKind.Delete);
        operation.KeepFiles = keepFiles;

        operations.Add(operation);
        await operations.SaveAsync(cancellationToken);

        scheduler.Enqueue(operation.Id);

        return operation;
    }

    public async Task<Operation> QueueRenameRepoFolderAsync(string idOrSlug, string newRepoFolder, CancellationToken cancellationToken)
    {
        var workspace = await workspaces.RequireAsync(idOrSlug, cancellationToken);

        if (workspace.Status == WorkspaceStatus.Deleting)
        {
            throw DevHangarException.Conflict("The workspace is being deleted.");
        }

        var validated = RepoFolderName.Validate(newRepoFolder);

        if (validated == workspace.RepoFolder)
        {
            throw DevHangarException.Invalid($"The repo is already in '{validated}'.");
        }

        var operation = CreateOperation(workspace, OperationKind.RenameRepoFolder);
        operation.NewRepoFolder = validated;

        operations.Add(operation);
        await operations.SaveAsync(cancellationToken);

        scheduler.Enqueue(operation.Id);

        return operation;
    }

    public async Task<Workspace> UpdateOptionsAsync(string idOrSlug, UpdateWorkspaceOptionsCommand command, CancellationToken cancellationToken)
    {
        var workspace = await workspaces.RequireAsync(idOrSlug, cancellationToken);

        if (command.IdleStopMinutes is < 0)
        {
            throw DevHangarException.Invalid("Idle minutes cannot be negative.");
        }

        if (!string.IsNullOrWhiteSpace(command.DisplayName))
        {
            workspace.DisplayName = command.DisplayName.Trim();
        }

        workspace.AutoStart = command.AutoStart;
        workspace.IdleStopMinutes = command.IdleStopMinutes;
        workspace.GitUserName = SingleLineOrNull(command.GitUserName);
        workspace.GitUserEmail = SingleLineOrNull(command.GitUserEmail);

        await workspaces.SaveAsync(cancellationToken);

        return workspace;
    }

    public async Task<CreatedWorkspace> DuplicateAsync(string idOrSlug, string? newName, string? repoFolder, CancellationToken cancellationToken)
    {
        var source = await workspaces.RequireAsync(idOrSlug, cancellationToken);
        var copyRepoFolder = ChooseDuplicateRepoFolder(source, repoFolder);
        var slug = await ChooseDuplicateSlugAsync(source, newName, cancellationToken);

        var copy = new Workspace
        {
            Slug = slug,
            DisplayName = string.IsNullOrWhiteSpace(newName) ? slug : newName.Trim(),
            RepoUrl = source.RepoUrl,
            Branch = source.Branch,
            RepoFolder = copyRepoFolder,
            CredentialId = source.CredentialId,
            AutoStart = source.AutoStart,
            IdleStopMinutes = source.IdleStopMinutes,
            GitUserName = source.GitUserName,
            GitUserEmail = source.GitUserEmail,
            ConfigSource = source.ConfigSource,
            MaterializeDetached = source.MaterializeDetached,
            TemplateId = source.TemplateId,
            CreatedAt = timeProvider.GetUtcNow(),
        };

        await CopyDetachedConfigAsync(source, copy, cancellationToken);

        var operation = CreateOperation(copy, OperationKind.Create);

        workspaces.Add(copy);
        operations.Add(operation);
        await workspaces.SaveAsync(cancellationToken);

        scheduler.Enqueue(operation.Id);

        return new CreatedWorkspace(copy, operation);
    }

    public async Task<ConnectInfo> GetConnectInfoAsync(string idOrSlug, CancellationToken cancellationToken)
    {
        var workspace = await workspaces.RequireAsync(idOrSlug, cancellationToken);
        var sshHostAlias = await settings.GetAsync(Setting.SshHostAliasKey, cancellationToken);

        if (string.IsNullOrWhiteSpace(sshHostAlias) && options.SshPort > 0)
        {
            // Nothing set up for the host's own SSH: use the built-in server's alias, which the Settings page
            // gives a ready-made ~/.ssh/config entry for.
            sshHostAlias = SshServerService.DefaultAlias;
        }

        return ConnectInfoBuilder.Build(workspace, sshHostAlias);
    }

    private async Task EnsureCredentialExistsAsync(Guid? credentialId, CancellationToken cancellationToken)
    {
        if (credentialId is null)
        {
            return;
        }

        var credential = await credentials.FindAsync(credentialId.Value, cancellationToken);

        if (credential is null)
        {
            throw DevHangarException.NotFound("Credential not found.");
        }
    }

    private async Task EnsureHostIsTrustedAsync(string repoUrl, CancellationToken cancellationToken)
    {
        var check = await hostKeys.CheckAsync(repoUrl, cancellationToken);

        if (check.UsesSsh && !check.IsTrusted)
        {
            throw DevHangarException.Invalid($"The SSH host key of {check.Host} has not been confirmed yet.");
        }
    }

    private async Task<string> ChooseDuplicateSlugAsync(Workspace source, string? newName, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(newName))
        {
            return await MakeUniqueAsync(SlugGenerator.Normalize($"{source.Slug}-copy"), cancellationToken);
        }

        var requested = SlugGenerator.Normalize(newName);

        if (await workspaces.SlugExistsAsync(requested, cancellationToken))
        {
            throw DevHangarException.Conflict($"A workspace named '{requested}' already exists.");
        }

        return requested;
    }

    private async Task CopyDetachedConfigAsync(Workspace source, Workspace copy, CancellationToken cancellationToken)
    {
        var existing = await configStore.ReadAsync(ConfigPaths.ForWorkspace(source.Slug), cancellationToken);

        if (existing is null)
        {
            copy.ConfigSource = ConfigSource.Repo;

            return;
        }

        var message = $"workspace({copy.Slug}): duplicate of {source.Slug}";

        await configStore.CopyAsync(ConfigPaths.ForWorkspace(source.Slug), ConfigPaths.ForWorkspace(copy.Slug), message, cancellationToken);
    }

    private static string? SingleLineOrNull(string? text)
    {
        var trimmed = text?.Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        if (trimmed.Contains('\n', StringComparison.Ordinal) || trimmed.Contains('\r', StringComparison.Ordinal))
        {
            throw DevHangarException.Invalid("Git identity must be a single line.");
        }

        return trimmed;
    }

    private WorkspaceView ToView(Workspace workspace)
    {
        var repoDirectory = fileSystem.GetRepoDirectory(workspace);

        return new WorkspaceView(workspace, devcontainer.HasRepoConfig(repoDirectory));
    }

    private async Task ApplyTemplateAsync(Workspace workspace, Guid? templateId, CancellationToken cancellationToken)
    {
        if (templateId is null)
        {
            return;
        }

        var template = await templates.FindByIdAsync(templateId.Value, cancellationToken);

        if (template is null)
        {
            throw DevHangarException.NotFound("Template not found.");
        }

        var message = $"workspace({workspace.Slug}): create from template {template.Slug}";
        var target = ConfigPaths.ForWorkspace(workspace.Slug);

        await configStore.CopyAsync(ConfigPaths.ForTemplate(template.Slug), target, message, cancellationToken);

        workspace.ConfigSource = ConfigSource.Detached;
        workspace.TemplateId = template.Id;
    }

    private static OperationKind[] KindsFor(WorkspaceAction action)
    {
        return action switch
        {
            WorkspaceAction.Start => [OperationKind.Start],
            WorkspaceAction.Stop => [OperationKind.Stop],
            WorkspaceAction.Restart => [OperationKind.Stop, OperationKind.Start],
            WorkspaceAction.Rebuild => [OperationKind.Rebuild],
            WorkspaceAction.RebuildNoCache => [OperationKind.Rebuild],
            WorkspaceAction.Pull => [OperationKind.Pull],
            _ => throw new ArgumentOutOfRangeException(nameof(action), action, null),
        };
    }

    private static string ValidateRepoUrl(string? repoUrl)
    {
        var trimmed = repoUrl?.Trim() ?? "";

        if (trimmed.Length == 0 || trimmed.StartsWith('-') || trimmed.Any(char.IsWhiteSpace))
        {
            throw DevHangarException.Invalid("A valid repository URL is required.");
        }

        return trimmed;
    }

    private static string? ValidateBranch(string? branch)
    {
        if (string.IsNullOrWhiteSpace(branch))
        {
            return null;
        }

        var trimmed = branch.Trim();

        if (trimmed.StartsWith('-') || trimmed.Any(char.IsWhiteSpace))
        {
            throw DevHangarException.Invalid("Invalid branch name.");
        }

        return trimmed;
    }

    private static string ChooseRepoFolder(string? requested, string repoUrl)
    {
        if (string.IsNullOrWhiteSpace(requested))
        {
            return RepoFolderName.FromRepoUrl(repoUrl);
        }

        return RepoFolderName.Validate(requested);
    }

    private static string ChooseDuplicateRepoFolder(Workspace source, string? requested)
    {
        if (string.IsNullOrWhiteSpace(requested))
        {
            return source.RepoFolder;
        }

        return RepoFolderName.Validate(requested);
    }

    private async Task<string> ChooseSlugAsync(CreateWorkspaceCommand command, string repoUrl, CancellationToken cancellationToken)
    {
        var nameWasGiven = !string.IsNullOrWhiteSpace(command.Name);

        if (nameWasGiven)
        {
            var requested = SlugGenerator.Normalize(command.Name!);
            var taken = await workspaces.SlugExistsAsync(requested, cancellationToken);

            if (taken)
            {
                throw DevHangarException.Conflict($"A workspace named '{requested}' already exists.");
            }

            return requested;
        }

        var suggested = SlugGenerator.FromRepoUrl(repoUrl);

        return await MakeUniqueAsync(suggested, cancellationToken);
    }

    private async Task<string> MakeUniqueAsync(string slug, CancellationToken cancellationToken)
    {
        var candidate = slug;
        var number = 2;

        while (await workspaces.SlugExistsAsync(candidate, cancellationToken))
        {
            candidate = $"{slug}-{number}";
            number++;
        }

        return candidate;
    }

    private Operation CreateOperation(Workspace workspace, OperationKind kind)
    {
        var queuedAt = timeProvider.GetUtcNow();
        var operationId = Guid.NewGuid();

        return new Operation
        {
            Id = operationId,
            WorkspaceId = workspace.Id,
            Kind = kind,
            QueuedAt = queuedAt,
            LogPath = fileSystem.GetOperationLogPath(workspace.Slug, operationId, queuedAt, kind.ToString()),
        };
    }
}
