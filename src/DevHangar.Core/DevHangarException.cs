namespace DevHangar.Core;

public enum DevHangarErrorKind
{
    Failed,
    NotFound,
    Conflict,
    Invalid,
    Unauthorized,
    TooManyRequests,
}

/// <summary>
/// The one exception type for expected failures. The API maps <see cref="Kind"/> to an HTTP status.
/// </summary>
public class DevHangarException : Exception
{
    public DevHangarException()
    {
    }

    public DevHangarException(string message)
        : base(message)
    {
    }

    public DevHangarException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public DevHangarException(DevHangarErrorKind kind, string message)
        : base(message)
    {
        Kind = kind;
    }

    public DevHangarErrorKind Kind { get; }

    public static DevHangarException NotFound(string message)
    {
        return new DevHangarException(DevHangarErrorKind.NotFound, message);
    }

    public static DevHangarException Conflict(string message)
    {
        return new DevHangarException(DevHangarErrorKind.Conflict, message);
    }

    public static DevHangarException Invalid(string message)
    {
        return new DevHangarException(DevHangarErrorKind.Invalid, message);
    }

    public static DevHangarException Unauthorized(string message)
    {
        return new DevHangarException(DevHangarErrorKind.Unauthorized, message);
    }

    public static DevHangarException TooManyRequests(string message)
    {
        return new DevHangarException(DevHangarErrorKind.TooManyRequests, message);
    }
}
