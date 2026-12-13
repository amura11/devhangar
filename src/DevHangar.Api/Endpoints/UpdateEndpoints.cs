using DevHangar.Core.Updates;

namespace DevHangar.Api.Endpoints;

public static class UpdateEndpoints
{
    public static void MapUpdateEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/update");

        group.MapGet("/", GetStatusAsync);
        group.MapPost("/check", CheckAsync);
        group.MapPost("/start", StartAsync);
        group.MapGet("/settings", GetSettingsAsync);
        group.MapPut("/settings", SaveSettingsAsync);
    }

    private static async Task<IResult> GetStatusAsync(IUpdateService service, CancellationToken cancellationToken)
    {
        var status = await service.GetStatusAsync(cancellationToken);

        return Results.Ok(status);
    }

    private static async Task<IResult> CheckAsync(IUpdateService service, CancellationToken cancellationToken)
    {
        var status = await service.CheckAsync(cancellationToken);

        return Results.Ok(status);
    }

    private static async Task<IResult> StartAsync(IUpdateService service, CancellationToken cancellationToken)
    {
        await service.StartUpdateAsync(cancellationToken);

        return Results.Accepted();
    }

    private static async Task<IResult> GetSettingsAsync(IUpdateService service, CancellationToken cancellationToken)
    {
        var settings = await service.GetSettingsAsync(cancellationToken);

        return Results.Ok(settings);
    }

    private static async Task<IResult> SaveSettingsAsync(UpdateSettings request, IUpdateService service, CancellationToken cancellationToken)
    {
        var saved = await service.SaveSettingsAsync(request, cancellationToken);

        return Results.Ok(saved);
    }
}
