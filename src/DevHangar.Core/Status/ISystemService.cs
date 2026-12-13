namespace DevHangar.Core.Status;

public interface ISystemService
{
    Task<SystemStatus> GetStatusAsync(CancellationToken cancellationToken);
}
