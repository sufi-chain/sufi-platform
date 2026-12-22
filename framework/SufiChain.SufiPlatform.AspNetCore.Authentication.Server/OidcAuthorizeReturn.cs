using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace SufiChain.SufiPlatform.AspNetCore.Authentication.Server;

/// <summary>
/// Remembers an in-progress <c>/connect/authorize</c> return URL across the Blazor login page.
/// Interactive Server can drop the query string, and the console would otherwise open the panel
/// instead of finishing the native app sign-in.
/// </summary>
public static class OidcAuthorizeReturn
{
    public const string CookieName = "Sufi.AuthorizeReturn";

    public static bool TryRead(string? url, out string pathAndQuery)
    {
        pathAndQuery = string.Empty;
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        var decoded = url.Trim();
        for (var i = 0; i < 2 && decoded.Contains('%', StringComparison.Ordinal); i++)
        {
            decoded = Uri.UnescapeDataString(decoded);
        }

        if (!IsAuthorizePath(decoded)
            || decoded.Contains('\\', StringComparison.Ordinal)
            || decoded.Contains('\r')
            || decoded.Contains('\n')
            || decoded.Contains("..", StringComparison.Ordinal))
        {
            return false;
        }

        pathAndQuery = decoded;
        return true;
    }

    private static bool IsAuthorizePath(string decoded)
    {
        const string authorizePath = "/connect/authorize";
        if (!decoded.StartsWith(authorizePath, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (decoded.Length == authorizePath.Length)
        {
            return true;
        }

        var next = decoded[authorizePath.Length];
        return next is '?' or '/';
    }

    public static string? ReadCookie(HttpRequest request)
    {
        if (!request.Cookies.TryGetValue(CookieName, out var payload) || string.IsNullOrWhiteSpace(payload))
        {
            return null;
        }

        try
        {
            return Encoding.UTF8.GetString(Convert.FromBase64String(payload));
        }
        catch (FormatException)
        {
            return null;
        }
    }

    public static void WriteCookie(HttpContext context, string pathAndQuery)
    {
        context.Response.Cookies.Append(CookieName, Convert.ToBase64String(Encoding.UTF8.GetBytes(pathAndQuery)), new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Secure = context.Request.IsHttps,
            MaxAge = TimeSpan.FromMinutes(10),
            Path = "/"
        });
    }

    public static void ClearCookie(HttpContext context)
    {
        context.Response.Cookies.Delete(CookieName, new CookieOptions
        {
            Secure = context.Request.IsHttps,
            Path = "/"
        });
    }
}

/// <summary>
/// Stores the authorize return URL when the browser is sent to the login page.
/// </summary>
public sealed class OidcAuthorizeReturnMiddleware
{
    private readonly RequestDelegate _next;

    public OidcAuthorizeReturnMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public Task InvokeAsync(HttpContext context)
    {
        if (HttpMethods.IsGet(context.Request.Method)
            && context.Request.Path.StartsWithSegments("/account/login")
            && (context.Request.Query.TryGetValue("returnUrl", out var raw) || context.Request.Query.TryGetValue("ReturnUrl", out raw))
            && OidcAuthorizeReturn.TryRead(raw.ToString(), out var pathAndQuery))
        {
            OidcAuthorizeReturn.WriteCookie(context, pathAndQuery);
        }

        return _next(context);
    }
}

public sealed class OidcAuthorizeReturnStartupFilter : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
    {
        return app =>
        {
            app.UseMiddleware<OidcAuthorizeReturnMiddleware>();
            next(app);
        };
    }
}
