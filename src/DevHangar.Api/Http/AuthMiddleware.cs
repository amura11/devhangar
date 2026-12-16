using DevHangar.Api.Contracts;
using DevHangar.Core;
using DevHangar.Core.Auth;

namespace DevHangar.Api.Http;

/// <summary>
/// Requires a valid session for the API and the hubs. The built UI files, the health check (used by Docker) and
/// the login endpoints stay open, so the login page can load.
/// </summary>
public sealed class AuthMiddleware(RequestDelegate next, DevHangarOptions options)
{
    private const string HealthPath = "/api/health";

    public async Task InvokeAsync(HttpContext context, IAuthService auth)
    {
        if (!options.AuthRequired || !NeedsSession(context.Request.Path))
        {
            await next(context);

            return;
        }

        var token = SessionCookie.Read(context.Request);
        var authenticated = await auth.IsAuthenticatedAsync(token, context.RequestAborted);

        if (authenticated)
        {
            await next(context);

            return;
        }

        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        await context.Response.WriteAsJsonAsync(new ErrorResponse("Log in to continue."), context.RequestAborted);
    }

    private static bool NeedsSession(PathString path)
    {
        if (path.Equals(HealthPath, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (path.StartsWithSegments("/api/auth"))
        {
            return false;
        }

        return path.StartsWithSegments("/api") || path.StartsWithSegments("/hubs");
    }
}
