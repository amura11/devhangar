using DevHangar.Api.Contracts;
using DevHangar.Core.Catalog;

namespace DevHangar.Api.Endpoints;

public static class CatalogEndpoints
{
    public static void MapCatalogEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/catalog");

        group.MapGet("/features", ListFeaturesAsync);
        group.MapGet("/templates", ListTemplatesAsync);
        group.MapPost("/templates/import", ImportAsync);
    }

    private static async Task<IResult> ListFeaturesAsync(ICatalogService service, CancellationToken cancellationToken)
    {
        var features = await service.ListFeaturesAsync(cancellationToken);

        return Results.Ok(features);
    }

    private static async Task<IResult> ListTemplatesAsync(ICatalogService service, CancellationToken cancellationToken)
    {
        var templates = await service.ListTemplatesAsync(cancellationToken);

        return Results.Ok(templates);
    }

    private static async Task<IResult> ImportAsync(ImportTemplateRequest request, ICatalogService service, CancellationToken cancellationToken)
    {
        var template = await service.ImportTemplateAsync(request.Id, request.OptionsJson, cancellationToken);

        return Results.Created($"/api/templates/{template.Id}", template.ToDto());
    }
}
