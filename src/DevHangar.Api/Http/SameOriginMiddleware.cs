namespace DevHangar.Api.Http;

/// <summary>
/// Rejects state-changing requests that come from another origin, so a web page elsewhere cannot drive the API
/// from the user's browser (CSRF and DNS rebinding, design §12).
/// </summary>
public sealed class SameOriginMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var needsCheck = IsStateChanging(context.Request) || IsHubRequest(context.Request);

        if (needsCheck && !IsSameOrigin(context.Request))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;

            return;
        }

        await next(context);
    }

    /// <summary>
    /// A WebSocket handshake is a GET, so browsers would let any page open one. The hubs include a shell, so check them too.
    /// </summary>
    private static bool IsHubRequest(HttpRequest request)
    {
        return request.Path.StartsWithSegments("/hubs");
    }

    private static bool IsStateChanging(HttpRequest request)
    {
        return !HttpMethods.IsGet(request.Method)
            && !HttpMethods.IsHead(request.Method)
            && !HttpMethods.IsOptions(request.Method);
    }

    private static bool IsSameOrigin(HttpRequest request)
    {
        string origin = request.Headers.Origin.ToString();

        if (origin.Length == 0)
        {
            return true;
        }

        var parsed = Uri.TryCreate(origin, UriKind.Absolute, out var originUri);

        if (!parsed)
        {
            return false;
        }

        return string.Equals(originUri!.Authority, request.Host.Value, StringComparison.OrdinalIgnoreCase);
    }
}
