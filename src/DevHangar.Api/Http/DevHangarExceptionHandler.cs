using DevHangar.Api.Contracts;
using DevHangar.Core;
using Microsoft.AspNetCore.Diagnostics;

namespace DevHangar.Api.Http;

public sealed class DevHangarExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not DevHangarException devHangarException)
        {
            return false;
        }

        httpContext.Response.StatusCode = StatusCodeFor(devHangarException.Kind);

        var body = new ErrorResponse(devHangarException.Message);
        await httpContext.Response.WriteAsJsonAsync(body, cancellationToken);

        return true;
    }

    private static int StatusCodeFor(DevHangarErrorKind kind)
    {
        return kind switch
        {
            DevHangarErrorKind.NotFound => StatusCodes.Status404NotFound,
            DevHangarErrorKind.Conflict => StatusCodes.Status409Conflict,
            DevHangarErrorKind.Invalid => StatusCodes.Status400BadRequest,
            DevHangarErrorKind.Unauthorized => StatusCodes.Status401Unauthorized,
            DevHangarErrorKind.TooManyRequests => StatusCodes.Status429TooManyRequests,
            _ => StatusCodes.Status500InternalServerError,
        };
    }
}
