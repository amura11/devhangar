namespace DevHangar.Core.Auth;

/// <summary>
/// Slows down password guessing: after a few failures inside a minute, further attempts are refused until the
/// oldest failure ages out.
/// </summary>
public sealed class LoginThrottle(TimeProvider timeProvider)
{
    public const int MaxFailures = 5;

    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    private readonly List<DateTimeOffset> _failures = [];
    private readonly object _lock = new();

    public bool IsBlocked()
    {
        lock (_lock)
        {
            DropExpired();

            return _failures.Count >= MaxFailures;
        }
    }

    public void RecordFailure()
    {
        lock (_lock)
        {
            DropExpired();
            _failures.Add(timeProvider.GetUtcNow());
        }
    }

    public void Reset()
    {
        lock (_lock)
        {
            _failures.Clear();
        }
    }

    private void DropExpired()
    {
        var cutoff = timeProvider.GetUtcNow() - Window;
        _failures.RemoveAll(failure => failure <= cutoff);
    }
}
