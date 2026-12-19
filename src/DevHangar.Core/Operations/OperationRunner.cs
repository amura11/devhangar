using System.Diagnostics.CodeAnalysis;
using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;
using DevHangar.Core.EnvVars;
using DevHangar.Core.Git;
using DevHangar.Core.Workspaces;
using Microsoft.Extensions.Logging;

namespace DevHangar.Core.Operations;

/// <summary>
/// Executes one queued operation: updates the workspace status and streams the log to disk and to live subscribers.
/// </summary>
public sealed class OperationRunner(
    IWorkspaceStore workspaces,
    IOperationStore operations,
    IWorkspaceFileSystem fileSystem,
    IConfigStore configStore,
    IGitClient git,
    IGitAuthProvider gitAuth,
    IGitIdentityApplier identityApplier,
    IEnvironmentResolver environmentResolver,
    IEnvironmentApplier environmentApplier,
    IDevcontainerCli devcontainer,
    IContainerEngine containers,
    IOperationEvents events,
    TimeProvider timeProvider,
    ILogger<OperationRunner> logger) : IOperationRunner
{
    public async Task RunAsync(Guid operationId, CancellationToken cancellationToken)
    {
        var operation = await operations.FindAsync(operationId, CancellationToken.None);

        if (operation is null)
        {
            return;
        }

        var workspace = await workspaces.FindByIdAsync(operation.WorkspaceId, CancellationToken.None);

        if (workspace is null)
        {
            await FinishAsync(operation, OperationState.Failed, "Workspace not found");

            return;
        }

        await MarkRunningAsync(operation, workspace);

        using var fileLog = fileSystem.OpenLog(operation.LogPath);
        var log = new EventLogSink(operation.Id, fileLog, events);

        var outcome = await ExecuteAsync(operation, workspace, log, cancellationToken);

        await FinishAsync(operation, outcome.State, outcome.Summary);
    }

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "Top-level boundary of an operation: any failure is recorded on the operation and workspace.")]
    private async Task<OperationOutcome> ExecuteAsync(
        Operation operation,
        Workspace workspace,
        ILogSink log,
        CancellationToken cancellationToken)
    {
        try
        {
            await DispatchAsync(operation, workspace, log, cancellationToken);
            WriteLine(log, LogChannel.Stdout, "✓ Done");

            return new OperationOutcome(OperationState.Succeeded, "Done");
        }
        catch (OperationCanceledException)
        {
            WriteLine(log, LogChannel.Stderr, "Cancelled");
            await MarkErrorUnlessDeletingAsync(operation, workspace, "Cancelled");

            return new OperationOutcome(OperationState.Cancelled, "Cancelled");
        }
        catch (DevHangarException exception)
        {
            return await FailAsync(operation, workspace, log, exception.Message);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Operation {OperationId} ({Kind}) crashed", operation.Id, operation.Kind);

            return await FailAsync(operation, workspace, log, exception.Message);
        }
    }

    private Task DispatchAsync(Operation operation, Workspace workspace, ILogSink log, CancellationToken cancellationToken)
    {
        return operation.Kind switch
        {
            OperationKind.Create => CreateAsync(workspace, log, cancellationToken),
            OperationKind.Start => BringUpAsync(workspace, log, removeExisting: false, noCache: false, cancellationToken),
            OperationKind.Rebuild => BringUpAsync(workspace, log, removeExisting: true, operation.NoCache, cancellationToken),
            OperationKind.Pull => PullAsync(workspace, log, cancellationToken),
            OperationKind.Stop => StopAsync(workspace, operation, log, cancellationToken),
            OperationKind.Delete => DeleteAsync(workspace, operation, log, cancellationToken),
            OperationKind.RenameRepoFolder => RenameRepoFolderAsync(workspace, operation, log, cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(operation), operation.Kind, null),
        };
    }

    private async Task CreateAsync(Workspace workspace, ILogSink log, CancellationToken cancellationToken)
    {
        if (fileSystem.IsCloned(workspace))
        {
            WriteLine(log, LogChannel.Stdout, "→ Repo already cloned, skipping clone");
        }
        else
        {
            await CloneAsync(workspace, log, cancellationToken);
        }

        await DetectConfigAndBringUpAsync(workspace, log, cancellationToken);
    }

    private async Task DetectConfigAndBringUpAsync(Workspace workspace, ILogSink log, CancellationToken cancellationToken)
    {
        WriteLine(log, LogChannel.Stdout, "→ Detecting devcontainer config");

        var repoDirectory = fileSystem.GetRepoDirectory(workspace);
        var repoHasConfig = devcontainer.HasRepoConfig(repoDirectory);
        var usesDetached = workspace.ConfigSource == ConfigSource.Detached;

        if (usesDetached)
        {
            WriteLine(log, LogChannel.Stdout, "→ Using the Detached Config");
        }
        else if (!repoHasConfig)
        {
            WriteLine(log, LogChannel.Stdout, "→ The repo has no devcontainer config. Choose a Template or write one to continue.");
            await SetStatusAsync(workspace, WorkspaceStatus.NeedsConfig, "Choose a devcontainer config to continue");

            return;
        }

        await BringUpAsync(workspace, log, removeExisting: false, noCache: false, cancellationToken);
    }

    private async Task CloneAsync(Workspace workspace, ILogSink log, CancellationToken cancellationToken)
    {
        await SetStatusAsync(workspace, WorkspaceStatus.Cloning, null);
        WriteLine(log, LogChannel.Stdout, $"→ Cloning {workspace.RepoUrl}");

        fileSystem.PrepareForClone(workspace);
        var repoDirectory = fileSystem.GetRepoDirectory(workspace);

        var auth = await gitAuth.GetAuthAsync(workspace, cancellationToken);

        await git.CloneAsync(workspace.RepoUrl, workspace.Branch, repoDirectory, auth, log, cancellationToken);
    }

    private async Task BringUpAsync(Workspace workspace, ILogSink log, bool removeExisting, bool noCache, CancellationToken cancellationToken)
    {
        await SetStatusAsync(workspace, WorkspaceStatus.Building, null);

        var action = removeExisting ? "Rebuilding" : "Building and starting";
        WriteLine(log, LogChannel.Stdout, $"→ {action} container");

        var configPath = PrepareConfig(workspace, log);

        var environment = await environmentResolver.ResolveAsync(workspace.Id, cancellationToken);

        var request = new DevcontainerUpRequest(
            workspace.Id,
            fileSystem.GetRepoDirectory(workspace),
            removeExisting,
            BuildWithoutCache: noCache,
            configPath,
            environment);

        var result = await devcontainer.UpAsync(request, log, cancellationToken);

        var preferredName = $"devhangar-{workspace.Slug}";
        var containerName = await containers.RenameAsync(result.ContainerId, preferredName, CancellationToken.None);
        WriteLine(log, LogChannel.Stdout, $"→ Container is named {containerName}");

        workspace.ContainerId = result.ContainerId;
        workspace.ContainerName = containerName;
        workspace.RemoteWorkspaceFolder = result.RemoteWorkspaceFolder;
        workspace.LastStartedAt = timeProvider.GetUtcNow();

        await identityApplier.ApplyAsync(workspace, configPath, log, cancellationToken);
        await environmentApplier.ApplyAsync(workspace, result.ContainerId, log, cancellationToken);
        await SetStatusAsync(workspace, WorkspaceStatus.Running, null);
    }

    /// <summary>
    /// Returns the --config path for a Detached Config, or null when the CLI should find the config in the repo.
    /// </summary>
    private string? PrepareConfig(Workspace workspace, ILogSink log)
    {
        if (workspace.ConfigSource != ConfigSource.Detached)
        {
            return null;
        }

        var directory = configStore.GetDirectoryPath(ConfigPaths.ForWorkspace(workspace.Slug));

        if (workspace.MaterializeDetached)
        {
            WriteLine(log, LogChannel.Stdout, "→ Copying the Detached Config into .devcontainer (git-excluded)");
            fileSystem.MaterializeConfig(workspace, directory);

            return null;
        }

        return Path.Combine(directory, ConfigPaths.FileName);
    }

    private async Task PullAsync(Workspace workspace, ILogSink log, CancellationToken cancellationToken)
    {
        if (!fileSystem.IsCloned(workspace))
        {
            throw new DevHangarException("The repository has not been cloned yet.");
        }

        WriteLine(log, LogChannel.Stdout, "→ Pulling (fast-forward only)");

        var auth = await gitAuth.GetAuthAsync(workspace, cancellationToken);
        var repoDirectory = fileSystem.GetRepoDirectory(workspace);

        await git.PullFastForwardAsync(repoDirectory, auth, log, cancellationToken);
    }

    private async Task StopAsync(Workspace workspace, Operation operation, ILogSink log, CancellationToken cancellationToken)
    {
        var container = await containers.FindWorkspaceContainerAsync(workspace.Id, cancellationToken);

        if (container is not null)
        {
            var services = await containers.ListComposeServicesAsync(container.Id, cancellationToken);

            WriteLine(log, LogChannel.Stdout, $"→ Stopping {container.Name}");
            await containers.StopAsync(container.Id, cancellationToken);

            await StopOtherServicesAsync(services, container.Id, log, cancellationToken);
        }

        await SetStatusAsync(workspace, WorkspaceStatus.Stopped, operation.Reason);
    }

    private async Task StopOtherServicesAsync(IReadOnlyList<ComposeService> services, string primaryId, ILogSink log, CancellationToken cancellationToken)
    {
        foreach (var service in services.Where(service => service.Container.Id != primaryId))
        {
            WriteLine(log, LogChannel.Stdout, $"→ Stopping service {service.ServiceName}");
            await containers.StopAsync(service.Container.Id, cancellationToken);
        }
    }

    private async Task RemoveOtherServicesAsync(IReadOnlyList<ComposeService> services, string primaryId, ILogSink log, CancellationToken cancellationToken)
    {
        foreach (var service in services.Where(service => service.Container.Id != primaryId))
        {
            WriteLine(log, LogChannel.Stdout, $"→ Removing service {service.ServiceName}");
            await containers.RemoveAsync(service.Container.Id, cancellationToken);
        }

        if (services.Count > 0)
        {
            await containers.RemoveComposeNetworksAsync(services[0].Project, cancellationToken);
        }
    }

    private async Task DeleteAsync(Workspace workspace, Operation operation, ILogSink log, CancellationToken cancellationToken)
    {
        await SetStatusAsync(workspace, WorkspaceStatus.Deleting, null);
        await RemoveContainerAndServicesAsync(workspace, log, cancellationToken);

        if (operation.KeepFiles)
        {
            var repoDirectory = fileSystem.GetRepoDirectory(workspace);
            WriteLine(log, LogChannel.Stdout, $"→ Keeping files in {repoDirectory}");
        }
        else
        {
            WriteLine(log, LogChannel.Stdout, "→ Deleting workspace files");
            fileSystem.DeleteWorkspace(workspace.Slug);
        }

        await configStore.DeleteAsync(
            ConfigPaths.ForWorkspace(workspace.Slug),
            $"workspace({workspace.Slug}): delete",
            CancellationToken.None);

        operations.RemoveForWorkspaceExcept(workspace.Id, operation.Id);
        workspaces.Remove(workspace);
        await workspaces.SaveAsync(CancellationToken.None);

        await events.WorkspaceDeletedAsync(workspace.Id);
    }

    /// <summary>
    /// The container's bind mount and its compose project name both come from the folder path, so the container
    /// cannot follow the folder: it is removed, and brought up again from the new path if it was running.
    /// The folder moves first so that a name collision fails before anything else changes.
    /// </summary>
    private async Task RenameRepoFolderAsync(Workspace workspace, Operation operation, ILogSink log, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(operation.NewRepoFolder))
        {
            throw new DevHangarException("The operation has no new folder name.");
        }

        var wasRunning = workspace.Status == WorkspaceStatus.Running;

        WriteLine(log, LogChannel.Stdout, $"→ Moving the repo folder from {workspace.RepoFolder} to {operation.NewRepoFolder}");
        fileSystem.MoveRepoFolder(workspace, operation.NewRepoFolder);
        workspace.RepoFolder = operation.NewRepoFolder;
        await workspaces.SaveAsync(CancellationToken.None);

        await RemoveContainerAndServicesAsync(workspace, log, cancellationToken);
        workspace.ContainerId = null;
        workspace.ContainerName = null;
        workspace.RemoteWorkspaceFolder = null;

        if (wasRunning)
        {
            await BringUpAsync(workspace, log, removeExisting: false, noCache: false, cancellationToken);

            return;
        }

        if (workspace.Status != WorkspaceStatus.NeedsConfig)
        {
            await SetStatusAsync(workspace, WorkspaceStatus.Stopped, null);
        }
    }

    private async Task RemoveContainerAndServicesAsync(Workspace workspace, ILogSink log, CancellationToken cancellationToken)
    {
        var container = await containers.FindWorkspaceContainerAsync(workspace.Id, cancellationToken);

        if (container is null)
        {
            return;
        }

        var services = await containers.ListComposeServicesAsync(container.Id, cancellationToken);

        WriteLine(log, LogChannel.Stdout, $"→ Removing container {container.Name}");
        await containers.RemoveAsync(container.Id, cancellationToken);

        await RemoveOtherServicesAsync(services, container.Id, log, cancellationToken);
    }

    private async Task<OperationOutcome> FailAsync(Operation operation, Workspace workspace, ILogSink log, string message)
    {
        WriteLine(log, LogChannel.Stderr, $"✗ {message}");
        await MarkErrorUnlessDeletingAsync(operation, workspace, message);

        return new OperationOutcome(OperationState.Failed, message);
    }

    private async Task MarkErrorUnlessDeletingAsync(Operation operation, Workspace workspace, string message)
    {
        if (operation.Kind is OperationKind.Delete or OperationKind.Pull)
        {
            return;
        }

        await SetStatusAsync(workspace, WorkspaceStatus.Error, message);
    }

    private async Task MarkRunningAsync(Operation operation, Workspace workspace)
    {
        operation.State = OperationState.Running;
        operation.StartedAt = timeProvider.GetUtcNow();
        workspace.LastOperationId = operation.Id;

        await operations.SaveAsync(CancellationToken.None);
    }

    private async Task FinishAsync(Operation operation, OperationState state, string summary)
    {
        operation.State = state;
        operation.Summary = summary;
        operation.FinishedAt = timeProvider.GetUtcNow();

        await operations.SaveAsync(CancellationToken.None);
        await events.OperationFinishedAsync(operation.Id, state);
    }

    private async Task SetStatusAsync(Workspace workspace, WorkspaceStatus status, string? message)
    {
        workspace.Status = status;
        workspace.StatusMessage = message;

        await workspaces.SaveAsync(CancellationToken.None);
        await events.WorkspaceStatusChangedAsync(workspace.Id, status.ToString(), message);
    }

    private static void WriteLine(ILogSink log, LogChannel channel, string text)
    {
        log.Write(new LogLine(channel, text));
    }

    private sealed record OperationOutcome(OperationState State, string Summary);
}
