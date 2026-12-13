using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;

namespace DevHangar.Core.Workspaces;

public sealed class WorkspaceService(
    IWorkspaceStore workspaces,
    IOperationStore operations,
    ISettingsStore settings,
    IWorkspaceFileSystem fileSystem,
    IOperationScheduler scheduler,
    TimeProvider timeProvider) : IWorkspaceService
{
    public Task<IReadOnlyList<Workspace>> ListAsync(CancellationToken cancellationToken)
    {
        return workspaces.ListAsync(cancellationToken);
    }

    public async Task<Workspace> GetAsync(string idOrSlug, CancellationToken cancellationToken)
    {
        var workspace = await workspaces.FindByIdOrSlugAsync(idOrSlug, cancellationToken);

        if (workspace is null)
        {
            throw DevHangarException.NotFound($"Workspace '{idOrSlug}' was not found.");
        }

        return workspace;
    }

    public async Task<CreatedWorkspace> CreateAsync(CreateWorkspaceCommand command, CancellationToken cancellationToken)
    {
        var repoUrl = ValidateRepoUrl(command.RepoUrl);
        var branch = ValidateBranch(command.Branch);
        var slug = await ChooseSlugAsync(command, repoUrl, cancellationToken);
        var displayName = string.IsNullOrWhiteSpace(command.Name) ? slug : command.Name.Trim();

        var workspace = new Workspace
        {
            Slug = slug,
            DisplayName = displayName,
            RepoUrl = repoUrl,
            Branch = branch,
            CreatedAt = timeProvider.GetUtcNow(),
        };

        var operation = CreateOperation(workspace, OperationKind.Create);

        workspaces.Add(workspace);
        operations.Add(operation);
        await workspaces.SaveAsync(cancellationToken);

        scheduler.Enqueue(operation.Id);

        return new CreatedWorkspace(workspace, operation);
    }

    public async Task<Operation> QueueActionAsync(string idOrSlug, WorkspaceAction action, CancellationToken cancellationToken)
    {
        var workspace = await GetAsync(idOrSlug, cancellationToken);

        if (workspace.Status == WorkspaceStatus.Deleting)
        {
            throw DevHangarException.Conflict("The workspace is being deleted.");
        }

        var kinds = KindsFor(action);
        var queued = kinds.Select(kind => CreateOperation(workspace, kind)).ToList();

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
        var workspace = await GetAsync(idOrSlug, cancellationToken);
        var operation = CreateOperation(workspace, OperationKind.Delete);
        operation.KeepFiles = keepFiles;

        operations.Add(operation);
        await operations.SaveAsync(cancellationToken);

        scheduler.Enqueue(operation.Id);

        return operation;
    }

    public async Task<ConnectInfo> GetConnectInfoAsync(string idOrSlug, CancellationToken cancellationToken)
    {
        var workspace = await GetAsync(idOrSlug, cancellationToken);
        var sshHostAlias = await settings.GetAsync(Setting.SshHostAliasKey, cancellationToken);

        return ConnectInfoBuilder.Build(workspace, sshHostAlias);
    }

    private static OperationKind[] KindsFor(WorkspaceAction action)
    {
        return action switch
        {
            WorkspaceAction.Start => [OperationKind.Start],
            WorkspaceAction.Stop => [OperationKind.Stop],
            WorkspaceAction.Restart => [OperationKind.Stop, OperationKind.Start],
            WorkspaceAction.Rebuild => [OperationKind.Rebuild],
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
