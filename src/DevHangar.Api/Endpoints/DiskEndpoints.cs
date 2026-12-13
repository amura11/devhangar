using DevHangar.Api.Contracts;
using DevHangar.Core.Backup;
using DevHangar.Core.Disk;

namespace DevHangar.Api.Endpoints;

public static class DiskEndpoints
{
    public static void MapDiskEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/disk", GetUsageAsync);
        app.MapPost("/api/disk/prune", PruneAsync);
        app.MapPost("/api/config-store/push", PushConfigStoreAsync);
    }

    private static async Task<IResult> GetUsageAsync(IDiskService service, CancellationToken cancellationToken)
    {
        var usage = await service.GetUsageAsync(cancellationToken);

        return Results.Ok(usage);
    }

    private static async Task<IResult> PruneAsync(PruneRequest request, IDiskService service, CancellationToken cancellationToken)
    {
        var summary = await service.PruneAsync(request.Target, cancellationToken);

        return Results.Ok(new { summary });
    }

    private static async Task<IResult> PushConfigStoreAsync(IConfigBackupService service, CancellationToken cancellationToken)
    {
        await service.PushAsync(cancellationToken);

        return Results.NoContent();
    }
}
