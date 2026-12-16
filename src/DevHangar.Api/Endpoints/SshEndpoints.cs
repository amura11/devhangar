using DevHangar.Api.Contracts;
using DevHangar.Core.Ssh;

namespace DevHangar.Api.Endpoints;

public static class SshEndpoints
{
    public static void MapSshEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/ssh");

        group.MapGet("/", GetInfoAsync);
        group.MapPost("/keys", AddKeyAsync);
        group.MapPost("/keys/generate", GenerateKeyAsync);
        group.MapDelete("/keys/{id}", RemoveKeyAsync);
    }

    private static async Task<IResult> GetInfoAsync(ISshServerService service, CancellationToken cancellationToken)
    {
        var info = await service.GetInfoAsync(cancellationToken);

        return Results.Ok(info);
    }

    private static async Task<IResult> AddKeyAsync(AddSshKeyRequest request, ISshServerService service, CancellationToken cancellationToken)
    {
        var key = await service.AddKeyAsync(request.Label ?? "", request.PublicKey, cancellationToken);

        return Results.Created($"/api/ssh/keys/{key.Id}", key);
    }

    private static async Task<IResult> GenerateKeyAsync(GenerateSshKeyRequest request, ISshServerService service, CancellationToken cancellationToken)
    {
        var generated = await service.GenerateKeyAsync(request.Label ?? "", cancellationToken);

        return Results.Ok(generated);
    }

    private static async Task<IResult> RemoveKeyAsync(string id, ISshServerService service, CancellationToken cancellationToken)
    {
        await service.RemoveKeyAsync(id, cancellationToken);

        return Results.NoContent();
    }
}
