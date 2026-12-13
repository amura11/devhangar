using DevHangar.Api.Contracts;
using DevHangar.Core.Workspaces;

namespace DevHangar.Api.Endpoints;

public static class WorkspaceConfigEndpoints
{
    public static void MapWorkspaceConfigEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/workspaces/{idOrSlug}/config");

        group.MapGet("/", GetAsync);
        group.MapPut("/", SaveAsync);
        group.MapPut("/source", SetSourceAsync);
        group.MapPut("/materialize", SetMaterializeAsync);
        group.MapGet("/history", GetHistoryAsync);
        group.MapGet("/history/{sha}", GetVersionAsync);
        group.MapPost("/history/{sha}/restore", RestoreAsync);
    }

    private static async Task<IResult> GetAsync(string idOrSlug, IWorkspaceConfigService service, CancellationToken cancellationToken)
    {
        var view = await service.GetAsync(idOrSlug, cancellationToken);

        return Results.Ok(view.ToDto());
    }

    private static async Task<IResult> SaveAsync(
        string idOrSlug,
        SaveConfigRequest request,
        IWorkspaceConfigService service,
        CancellationToken cancellationToken)
    {
        await service.SaveAsync(idOrSlug, request.Content, cancellationToken);

        return Results.NoContent();
    }

    private static async Task<IResult> SetSourceAsync(
        string idOrSlug,
        SetConfigSourceRequest request,
        IWorkspaceConfigService service,
        CancellationToken cancellationToken)
    {
        var command = new SetConfigSourceCommand(request.Source, request.TemplateId, request.CopyFromRepo, request.Content);
        await service.SetSourceAsync(idOrSlug, command, cancellationToken);

        return Results.NoContent();
    }

    private static async Task<IResult> SetMaterializeAsync(
        string idOrSlug,
        SetMaterializeRequest request,
        IWorkspaceConfigService service,
        CancellationToken cancellationToken)
    {
        await service.SetMaterializeAsync(idOrSlug, request.Materialize, cancellationToken);

        return Results.NoContent();
    }

    private static async Task<IResult> GetHistoryAsync(string idOrSlug, IWorkspaceConfigService service, CancellationToken cancellationToken)
    {
        var history = await service.GetHistoryAsync(idOrSlug, cancellationToken);

        return Results.Ok(history);
    }

    private static async Task<IResult> GetVersionAsync(
        string idOrSlug,
        string sha,
        IWorkspaceConfigService service,
        CancellationToken cancellationToken)
    {
        var version = await service.GetVersionAsync(idOrSlug, sha, cancellationToken);

        return Results.Ok(version);
    }

    private static async Task<IResult> RestoreAsync(
        string idOrSlug,
        string sha,
        IWorkspaceConfigService service,
        CancellationToken cancellationToken)
    {
        await service.RestoreAsync(idOrSlug, sha, cancellationToken);

        return Results.NoContent();
    }
}
