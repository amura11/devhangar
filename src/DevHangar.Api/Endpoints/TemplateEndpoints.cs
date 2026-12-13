using DevHangar.Api.Contracts;
using DevHangar.Core.Templates;

namespace DevHangar.Api.Endpoints;

public static class TemplateEndpoints
{
    public static void MapTemplateEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/templates");

        group.MapGet("/", ListAsync);
        group.MapPost("/", CreateAsync);
        group.MapGet("/{id:guid}", GetAsync);
        group.MapPut("/{id:guid}", UpdateAsync);
        group.MapDelete("/{id:guid}", DeleteAsync);
        group.MapGet("/{id:guid}/history", GetHistoryAsync);
        group.MapGet("/{id:guid}/history/{sha}", GetVersionAsync);
        group.MapPost("/{id:guid}/history/{sha}/restore", RestoreAsync);
    }

    private static async Task<IResult> ListAsync(ITemplateService service, CancellationToken cancellationToken)
    {
        var templates = await service.ListAsync(cancellationToken);
        var dtos = templates.Select(template => template.ToDto());

        return Results.Ok(dtos);
    }

    private static async Task<IResult> GetAsync(Guid id, ITemplateService service, CancellationToken cancellationToken)
    {
        var view = await service.GetAsync(id, cancellationToken);

        return Results.Ok(view.ToDto());
    }

    private static async Task<IResult> CreateAsync(SaveTemplateRequest request, ITemplateService service, CancellationToken cancellationToken)
    {
        var command = new CreateTemplateCommand(request.Name, request.Description, request.Content, request.FromWorkspace);
        var view = await service.CreateAsync(command, cancellationToken);

        return Results.Created($"/api/templates/{view.Template.Id}", view.ToDto());
    }

    private static async Task<IResult> UpdateAsync(
        Guid id,
        SaveTemplateRequest request,
        ITemplateService service,
        CancellationToken cancellationToken)
    {
        var command = new UpdateTemplateCommand(request.Name, request.Description, request.Content);
        var view = await service.UpdateAsync(id, command, cancellationToken);

        return Results.Ok(view.ToDto());
    }

    private static async Task<IResult> DeleteAsync(Guid id, ITemplateService service, CancellationToken cancellationToken)
    {
        await service.DeleteAsync(id, cancellationToken);

        return Results.NoContent();
    }

    private static async Task<IResult> GetHistoryAsync(Guid id, ITemplateService service, CancellationToken cancellationToken)
    {
        var history = await service.GetHistoryAsync(id, cancellationToken);

        return Results.Ok(history);
    }

    private static async Task<IResult> GetVersionAsync(Guid id, string sha, ITemplateService service, CancellationToken cancellationToken)
    {
        var version = await service.GetVersionAsync(id, sha, cancellationToken);

        return Results.Ok(version);
    }

    private static async Task<IResult> RestoreAsync(Guid id, string sha, ITemplateService service, CancellationToken cancellationToken)
    {
        await service.RestoreAsync(id, sha, cancellationToken);

        return Results.NoContent();
    }
}
