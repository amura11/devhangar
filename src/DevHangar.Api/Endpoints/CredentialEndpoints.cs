using DevHangar.Api.Contracts;
using DevHangar.Core.Credentials;

namespace DevHangar.Api.Endpoints;

public static class CredentialEndpoints
{
    public static void MapCredentialEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/credentials");

        group.MapGet("/", ListAsync);
        group.MapPost("/", CreateAsync);
        group.MapDelete("/{id:guid}", DeleteAsync);
    }

    private static async Task<IResult> ListAsync(ICredentialService service, CancellationToken cancellationToken)
    {
        var credentials = await service.ListAsync(cancellationToken);
        var dtos = credentials.Select(credential => credential.ToDto());

        return Results.Ok(dtos);
    }

    private static async Task<IResult> CreateAsync(CreateCredentialRequest request, ICredentialService service, CancellationToken cancellationToken)
    {
        var command = new CreateCredentialCommand(request.Label, request.Host, request.Username, request.Token);
        var credential = await service.CreateAsync(command, cancellationToken);

        return Results.Created($"/api/credentials/{credential.Id}", credential.ToDto());
    }

    private static async Task<IResult> DeleteAsync(Guid id, ICredentialService service, CancellationToken cancellationToken)
    {
        await service.DeleteAsync(id, cancellationToken);

        return Results.NoContent();
    }
}
