namespace DevHangar.Core.Checks;

public interface ISelfCheckService
{
    Task<IReadOnlyList<SystemCheck>> RunAsync(CancellationToken cancellationToken);
}
