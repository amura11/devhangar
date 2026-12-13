using DevHangar.Api.Contracts;
using DevHangar.Core.Operations;

namespace DevHangar.Api.Endpoints;

public static class OperationEndpoints
{
    public static void MapOperationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/operations");

        group.MapGet("/", ListAsync);
        group.MapGet("/{id:guid}/log", GetLogAsync);
        group.MapPost("/{id:guid}/cancel", Cancel);
    }

    private static async Task<IResult> ListAsync(Guid? workspaceId, IOperationService service, CancellationToken cancellationToken)
    {
        var operations = await service.ListAsync(workspaceId, cancellationToken);
        var dtos = operations.Select(operation => operation.ToDto());

        return Results.Ok(dtos);
    }

    private static async Task<IResult> GetLogAsync(Guid id, IOperationService service, CancellationToken cancellationToken)
    {
        var log = await service.ReadLogAsync(id, cancellationToken);

        return Results.Text(log, "text/plain; charset=utf-8");
    }

    private static IResult Cancel(Guid id, IOperationService service)
    {
        var cancelled = service.Cancel(id);

        return cancelled ? Results.Accepted() : Results.NotFound(new ErrorResponse("The operation is not running."));
    }
}
