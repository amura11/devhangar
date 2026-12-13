namespace DevHangar.Core.Operations;

public interface IOperationRunner
{
    Task RunAsync(Guid operationId, CancellationToken cancellationToken);
}
