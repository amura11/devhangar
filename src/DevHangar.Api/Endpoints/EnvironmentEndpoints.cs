using DevHangar.Core.EnvVars;

namespace DevHangar.Api.Endpoints;

public static class EnvironmentEndpoints
{
    public static void MapEnvironmentEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/env", ListGlobalAsync);
        app.MapPost("/api/env", CreateGlobalAsync);
        app.MapPut("/api/env/{id:guid}", UpdateAsync);
        app.MapDelete("/api/env/{id:guid}", DeleteAsync);

        app.MapGet("/api/workspaces/{idOrSlug}/env", ListForWorkspaceAsync);
        app.MapPost("/api/workspaces/{idOrSlug}/env", CreateForWorkspaceAsync);
        app.MapGet("/api/workspaces/{idOrSlug}/env/effective", GetEffectiveAsync);
        app.MapPost("/api/workspaces/{idOrSlug}/env/apply", ApplyAsync);
    }

    private static Task<IResult> ListGlobalAsync(IEnvironmentVariableService service, CancellationToken cancellationToken)
    {
        return ListAsync(null, service, cancellationToken);
    }

    private static Task<IResult> ListForWorkspaceAsync(string idOrSlug, IEnvironmentVariableService service, CancellationToken cancellationToken)
    {
        return ListAsync(idOrSlug, service, cancellationToken);
    }

    private static Task<IResult> CreateGlobalAsync(SaveEnvVarCommand command, IEnvironmentVariableService service, CancellationToken cancellationToken)
    {
        return CreateAsync(null, command, service, cancellationToken);
    }

    private static Task<IResult> CreateForWorkspaceAsync(
        string idOrSlug,
        SaveEnvVarCommand command,
        IEnvironmentVariableService service,
        CancellationToken cancellationToken)
    {
        return CreateAsync(idOrSlug, command, service, cancellationToken);
    }

    private static async Task<IResult> ListAsync(string? workspace, IEnvironmentVariableService service, CancellationToken cancellationToken)
    {
        var variables = await service.ListAsync(workspace, cancellationToken);

        return Results.Ok(variables);
    }

    private static async Task<IResult> CreateAsync(
        string? workspace,
        SaveEnvVarCommand command,
        IEnvironmentVariableService service,
        CancellationToken cancellationToken)
    {
        var created = await service.CreateAsync(workspace, command, cancellationToken);

        return Results.Created($"/api/env/{created.Id}", created);
    }

    private static async Task<IResult> UpdateAsync(Guid id, UpdateEnvVarCommand command, IEnvironmentVariableService service, CancellationToken cancellationToken)
    {
        var updated = await service.UpdateAsync(id, command, cancellationToken);

        return Results.Ok(updated);
    }

    private static async Task<IResult> DeleteAsync(Guid id, IEnvironmentVariableService service, CancellationToken cancellationToken)
    {
        await service.DeleteAsync(id, cancellationToken);

        return Results.NoContent();
    }

    private static async Task<IResult> GetEffectiveAsync(string idOrSlug, IEnvironmentVariableService service, CancellationToken cancellationToken)
    {
        var effective = await service.GetEffectiveAsync(idOrSlug, cancellationToken);

        return Results.Ok(effective);
    }

    private static async Task<IResult> ApplyAsync(string idOrSlug, IEnvironmentVariableService service, CancellationToken cancellationToken)
    {
        await service.ApplyToRunningAsync(idOrSlug, cancellationToken);

        return Results.NoContent();
    }
}
