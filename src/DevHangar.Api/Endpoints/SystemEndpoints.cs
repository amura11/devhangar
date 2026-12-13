using DevHangar.Core.Checks;
using DevHangar.Core.Status;

namespace DevHangar.Api.Endpoints;

public static class SystemEndpoints
{
    public static void MapSystemEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));
        app.MapGet("/api/system", GetStatusAsync);
        app.MapGet("/api/system/checks", RunChecksAsync);
    }

    private static async Task<IResult> RunChecksAsync(ISelfCheckService service, CancellationToken cancellationToken)
    {
        var checks = await service.RunAsync(cancellationToken);

        return Results.Ok(checks);
    }

    private static async Task<IResult> GetStatusAsync(ISystemService service, CancellationToken cancellationToken)
    {
        var status = await service.GetStatusAsync(cancellationToken);

        return Results.Ok(status);
    }
}
