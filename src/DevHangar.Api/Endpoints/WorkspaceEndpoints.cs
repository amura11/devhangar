using DevHangar.Api.Contracts;
using DevHangar.Core.Workspaces;

namespace DevHangar.Api.Endpoints;

public static class WorkspaceEndpoints
{
    public static void MapWorkspaceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/workspaces");

        group.MapGet("/", ListAsync);
        group.MapPost("/", CreateAsync);
        group.MapGet("/{idOrSlug}", GetAsync);
        group.MapPatch("/{idOrSlug}", UpdateOptionsAsync);
        group.MapPost("/{idOrSlug}/duplicate", DuplicateAsync);
        group.MapPost("/{idOrSlug}/repo-folder", RenameRepoFolderAsync);
        group.MapGet("/{idOrSlug}/ports", GetPortsAsync);
        group.MapGet("/{idOrSlug}/services", GetServicesAsync);
        group.MapDelete("/{idOrSlug}", DeleteAsync);
        group.MapGet("/{idOrSlug}/connect", GetConnectInfoAsync);
        group.MapPost("/{idOrSlug}/start", (string idOrSlug, IWorkspaceService service, CancellationToken ct) => QueueAsync(idOrSlug, WorkspaceAction.Start, service, ct));
        group.MapPost("/{idOrSlug}/stop", (string idOrSlug, IWorkspaceService service, CancellationToken ct) => QueueAsync(idOrSlug, WorkspaceAction.Stop, service, ct));
        group.MapPost("/{idOrSlug}/restart", (string idOrSlug, IWorkspaceService service, CancellationToken ct) => QueueAsync(idOrSlug, WorkspaceAction.Restart, service, ct));
        group.MapPost("/{idOrSlug}/rebuild", RebuildAsync);
        group.MapPost("/{idOrSlug}/pull", (string idOrSlug, IWorkspaceService service, CancellationToken ct) => QueueAsync(idOrSlug, WorkspaceAction.Pull, service, ct));
        group.MapGet("/{idOrSlug}/git", GetGitStatusAsync);
    }

    private static async Task<IResult> ListAsync(IWorkspaceService service, CancellationToken cancellationToken)
    {
        var workspaces = await service.ListAsync(cancellationToken);
        var dtos = workspaces.Select(view => view.ToDto());

        return Results.Ok(dtos);
    }

    private static async Task<IResult> GetAsync(string idOrSlug, IWorkspaceService service, CancellationToken cancellationToken)
    {
        var view = await service.GetAsync(idOrSlug, cancellationToken);

        return Results.Ok(view.ToDto());
    }

    private static async Task<IResult> CreateAsync(
        CreateWorkspaceRequest request,
        IWorkspaceService service,
        CancellationToken cancellationToken)
    {
        var command = new CreateWorkspaceCommand(
            request.RepoUrl,
            request.Branch,
            request.Name,
            request.TemplateId,
            request.CredentialId,
            request.RepoFolder);
        var created = await service.CreateAsync(command, cancellationToken);

        var view = new WorkspaceView(created.Workspace, RepoHasConfig: false);
        var response = new CreateWorkspaceResponse(view.ToDto(), created.Operation.Id);

        return Results.Created($"/api/workspaces/{created.Workspace.Slug}", response);
    }

    private static async Task<IResult> QueueAsync(
        string idOrSlug,
        WorkspaceAction action,
        IWorkspaceService service,
        CancellationToken cancellationToken)
    {
        var operation = await service.QueueActionAsync(idOrSlug, action, cancellationToken);

        return Results.Accepted(value: new OperationAcceptedResponse(operation.Id));
    }

    private static async Task<IResult> UpdateOptionsAsync(
        string idOrSlug,
        UpdateWorkspaceOptionsRequest request,
        IWorkspaceService service,
        CancellationToken cancellationToken)
    {
        var command = new UpdateWorkspaceOptionsCommand(
            request.DisplayName,
            request.AutoStart,
            request.IdleStopMinutes,
            request.GitUserName,
            request.GitUserEmail);

        var workspace = await service.UpdateOptionsAsync(idOrSlug, command, cancellationToken);
        var view = new WorkspaceView(workspace, RepoHasConfig: false);

        return Results.Ok(view.ToDto());
    }

    private static async Task<IResult> DuplicateAsync(
        string idOrSlug,
        DuplicateWorkspaceRequest request,
        IWorkspaceService service,
        CancellationToken cancellationToken)
    {
        var created = await service.DuplicateAsync(idOrSlug, request.Name, request.RepoFolder, cancellationToken);
        var view = new WorkspaceView(created.Workspace, RepoHasConfig: false);

        return Results.Created($"/api/workspaces/{created.Workspace.Slug}", new CreateWorkspaceResponse(view.ToDto(), created.Operation.Id));
    }

    private static async Task<IResult> RenameRepoFolderAsync(
        string idOrSlug,
        RenameRepoFolderRequest request,
        IWorkspaceService service,
        CancellationToken cancellationToken)
    {
        var operation = await service.QueueRenameRepoFolderAsync(idOrSlug, request.RepoFolder, cancellationToken);

        return Results.Accepted(value: new OperationAcceptedResponse(operation.Id));
    }

    private static async Task<IResult> GetPortsAsync(string idOrSlug, IWorkspaceRuntimeService service, CancellationToken cancellationToken)
    {
        var ports = await service.GetPortsAsync(idOrSlug, cancellationToken);

        return Results.Ok(ports);
    }

    private static async Task<IResult> GetServicesAsync(string idOrSlug, IWorkspaceRuntimeService service, CancellationToken cancellationToken)
    {
        var services = await service.GetServicesAsync(idOrSlug, cancellationToken);
        var dtos = services.Select(item => item.ToDto()).ToList();

        return Results.Ok(dtos);
    }

    private static Task<IResult> RebuildAsync(
        string idOrSlug,
        bool? noCache,
        IWorkspaceService service,
        CancellationToken cancellationToken)
    {
        var action = noCache == true ? WorkspaceAction.RebuildNoCache : WorkspaceAction.Rebuild;

        return QueueAsync(idOrSlug, action, service, cancellationToken);
    }

    private static async Task<IResult> GetGitStatusAsync(
        string idOrSlug,
        bool? refresh,
        IWorkspaceGitService service,
        CancellationToken cancellationToken)
    {
        var status = await service.GetStatusAsync(idOrSlug, refresh == true, cancellationToken);

        return Results.Ok(status);
    }

    private static async Task<IResult> DeleteAsync(
        string idOrSlug,
        bool? keepFiles,
        IWorkspaceService service,
        CancellationToken cancellationToken)
    {
        // Keeping the clone is the safe default, because it may hold unpushed work (design §4.4).
        var operation = await service.QueueDeleteAsync(idOrSlug, keepFiles ?? true, cancellationToken);

        return Results.Accepted(value: new OperationAcceptedResponse(operation.Id));
    }

    private static async Task<IResult> GetConnectInfoAsync(string idOrSlug, IWorkspaceService service, CancellationToken cancellationToken)
    {
        var info = await service.GetConnectInfoAsync(idOrSlug, cancellationToken);

        return Results.Ok(info);
    }
}
