using DevHangar.Api.Contracts;
using DevHangar.Core.Git;

namespace DevHangar.Api.Endpoints;

public static class HostKeyEndpoints
{
    public static void MapHostKeyEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/host-keys");

        group.MapPost("/check", CheckAsync);
        group.MapPost("/trust", TrustAsync);
    }

    private static async Task<IResult> CheckAsync(HostKeyRequest request, IHostKeyService service, CancellationToken cancellationToken)
    {
        var check = await service.CheckAsync(request.RepoUrl, cancellationToken);

        return Results.Ok(check);
    }

    private static async Task<IResult> TrustAsync(TrustHostKeyRequest request, IHostKeyService service, CancellationToken cancellationToken)
    {
        await service.TrustAsync(request.RepoUrl, request.Fingerprints, cancellationToken);

        return Results.NoContent();
    }
}
