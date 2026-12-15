using DevHangar.Api.Contracts;
using DevHangar.Api.Http;
using DevHangar.Core.Auth;

namespace DevHangar.Api.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth");

        group.MapGet("/", GetStatusAsync);
        group.MapPost("/setup", SetUpAsync);
        group.MapPost("/login", LogInAsync);
        group.MapPost("/logout", LogOut);
    }

    private static async Task<IResult> GetStatusAsync(HttpContext context, IAuthService auth, CancellationToken cancellationToken)
    {
        var token = SessionCookie.Read(context.Request);
        var status = await auth.GetStatusAsync(token, cancellationToken);

        return Results.Ok(status);
    }

    private static async Task<IResult> SetUpAsync(SetUpPasswordRequest request, HttpContext context, IAuthService auth, CancellationToken cancellationToken)
    {
        var token = await auth.SetUpAsync(request.SetupToken, request.Password, cancellationToken);
        SessionCookie.Write(context, token);

        return Results.NoContent();
    }

    private static async Task<IResult> LogInAsync(LogInRequest request, HttpContext context, IAuthService auth, CancellationToken cancellationToken)
    {
        var token = await auth.LogInAsync(request.Password, cancellationToken);
        SessionCookie.Write(context, token);

        return Results.NoContent();
    }

    private static IResult LogOut(HttpContext context)
    {
        SessionCookie.Delete(context);

        return Results.NoContent();
    }
}
