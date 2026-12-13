using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using DevHangar.Core.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DevHangar.Core.Operations;

/// <summary>
/// Takes operations off the scheduler and runs them. Different workspaces run in parallel,
/// but operations on one workspace run one at a time (design §5.1).
/// </summary>
public sealed class OperationDispatcher(
    IServiceScopeFactory scopeFactory,
    IOperationScheduler scheduler,
    ILogger<OperationDispatcher> logger) : BackgroundService
{
    private readonly ConcurrentDictionary<Guid, SemaphoreSlim> _workspaceLocks = new();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await FailInterruptedOperationsAsync(stoppingToken);

        await foreach (var operationId in scheduler.ReadAllAsync(stoppingToken))
        {
            _ = Task.Run(() => RunGuardedAsync(operationId, stoppingToken), CancellationToken.None);
        }
    }

    private async Task FailInterruptedOperationsAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var operations = scope.ServiceProvider.GetRequiredService<IOperationStore>();
        var timeProvider = scope.ServiceProvider.GetRequiredService<TimeProvider>();

        var unfinished = await operations.ListUnfinishedAsync(cancellationToken);

        foreach (var operation in unfinished)
        {
            operation.State = Domain.OperationState.Failed;
            operation.Summary = "Interrupted by a DevHangar restart";
            operation.FinishedAt = timeProvider.GetUtcNow();
        }

        await operations.SaveAsync(cancellationToken);
    }

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "Top-level boundary of a background task: one failed operation must not stop the dispatcher.")]
    private async Task RunGuardedAsync(Guid operationId, CancellationToken stoppingToken)
    {
        try
        {
            var workspaceId = await FindWorkspaceIdAsync(operationId, stoppingToken);

            if (workspaceId is null)
            {
                return;
            }

            var workspaceLock = _workspaceLocks.GetOrAdd(workspaceId.Value, _ => new SemaphoreSlim(1, 1));
            await workspaceLock.WaitAsync(stoppingToken);

            try
            {
                await RunAsync(operationId, stoppingToken);
            }
            finally
            {
                workspaceLock.Release();
            }
        }
        catch (OperationCanceledException)
        {
            // Shutting down.
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Dispatching operation {OperationId} failed", operationId);
        }
    }

    private async Task<Guid?> FindWorkspaceIdAsync(Guid operationId, CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var operations = scope.ServiceProvider.GetRequiredService<IOperationStore>();

        var operation = await operations.FindAsync(operationId, cancellationToken);

        return operation?.WorkspaceId;
    }

    private async Task RunAsync(Guid operationId, CancellationToken stoppingToken)
    {
        using var scope = scopeFactory.CreateScope();
        var runner = scope.ServiceProvider.GetRequiredService<IOperationRunner>();

        using var runToken = scheduler.BeginRun(operationId, stoppingToken);

        try
        {
            await runner.RunAsync(operationId, runToken.Token);
        }
        finally
        {
            scheduler.EndRun(operationId);
        }
    }
}
