using DevHangar.Api.Contracts;
using DevHangar.Core.Settings;

namespace DevHangar.Api.Endpoints;

public static class SettingsEndpoints
{
    public static void MapSettingsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/settings");

        group.MapGet("/", GetAsync);
        group.MapPut("/", UpdateAsync);
    }

    private static async Task<IResult> GetAsync(ISettingsService service, CancellationToken cancellationToken)
    {
        var settings = await service.GetAsync(cancellationToken);

        return Results.Ok(settings.ToDto());
    }

    private static async Task<IResult> UpdateAsync(SettingsDto dto, ISettingsService service, CancellationToken cancellationToken)
    {
        var updated = await service.UpdateAsync(dto.ToDomain(), cancellationToken);

        return Results.Ok(updated.ToDto());
    }
}
