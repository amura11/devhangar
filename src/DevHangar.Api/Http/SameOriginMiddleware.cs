namespace DevHangar.Api.Http;

/// <summary>
/// Rejects state-changing requests that come from another origin, so a web page elsewhere cannot drive the API
/// from the user's browser (CSRF and DNS rebinding, design §12).
/// </summary>
public sealed class SameOriginMiddleware(RequestDelegate next, IHostEnvironment environment, ILogger<SameOriginMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var needsCheck = IsStateChanging(context.Request) || IsHubRequest(context.Request);

        if (needsCheck && !IsAllowed(context.Request))
        {
            logger.LogWarning(
                "Rejected {Method} {Path}: Origin '{Origin}' does not match Host '{Host}'",
                context.Request.Method,
                context.Request.Path,
                context.Request.Headers.Origin.ToString(),
                context.Request.Host.Value);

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

    private bool IsAllowed(HttpRequest request)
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

        if (environment.IsDevelopment() && originUri!.IsLoopback)
        {
            // The Vite dev server (any port) proxies to this API from localhost.
            return true;
        }

        return string.Equals(originUri!.Authority, request.Host.Value, StringComparison.OrdinalIgnoreCase);
    }
}
