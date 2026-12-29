using Identity.Core.SessionManagement;
using Microsoft.AspNetCore.Http;

namespace Identity.Api;

// The only way a refresh token travels. Scripts cannot read the cookie, and the browser sends it
// only to the identity endpoints and only from our own pages.
internal static class RefreshTokenCookie
{
    private const string Name = "explorer.refresh";

    // Empty when there is no cookie; no session has an empty token.
    public static string Read(HttpRequest request)
    {
        return request.Cookies[Name] ?? "";
    }

    public static void Write(HttpResponse response, SessionTokens tokens)
    {
        var options = Options(response);
        options.Expires = tokens.RefreshTokenExpiresAt;
        response.Cookies.Append(Name, tokens.RefreshToken, options);
    }

    public static void Delete(HttpResponse response)
    {
        response.Cookies.Delete(Name, Options(response));
    }

    private static CookieOptions Options(HttpResponse response)
    {
        return new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Strict,
            // Local development runs over plain HTTP.
            Secure = response.HttpContext.Request.IsHttps,
            Path = "/api/identity"
        };
    }
}
