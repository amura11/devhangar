using DevHangar.Core.Auth;

namespace DevHangar.Api.Http;

public static class SessionCookie
{
    public const string Name = "devhangar_session";

    public static string? Read(HttpRequest request)
    {
        return request.Cookies[Name];
    }

    public static void Write(HttpContext context, string token)
    {
        var options = new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Strict,
            Secure = context.Request.IsHttps,
            MaxAge = SessionTokens.Lifetime,
            Path = "/",
        };

        context.Response.Cookies.Append(Name, token, options);
    }

    public static void Delete(HttpContext context)
    {
        context.Response.Cookies.Delete(Name, new CookieOptions { Path = "/" });
    }
}
