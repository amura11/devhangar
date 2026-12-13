namespace DevHangar.Core.Updates;

/// <summary>
/// Remembers the result of the latest registry check between requests.
/// </summary>
public sealed class UpdateCache
{
    private UpdateCheck? _last;

    public UpdateCheck? Last
    {
        get => Volatile.Read(ref _last);
        set => Volatile.Write(ref _last, value);
    }
}
