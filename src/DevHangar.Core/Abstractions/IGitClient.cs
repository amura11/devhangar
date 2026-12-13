namespace DevHangar.Core.Abstractions;

public interface IGitClient
{
    Task CloneAsync(string repoUrl, string? branch, string destinationDirectory, ILogSink log, CancellationToken cancellationToken);
}
