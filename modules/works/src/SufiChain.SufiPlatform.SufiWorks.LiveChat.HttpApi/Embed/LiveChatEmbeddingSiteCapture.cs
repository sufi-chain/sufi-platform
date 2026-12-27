using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat;

/// <summary>
/// Reads the embedding site once. The page uses the Referer origin. The API and hub use Origin.
/// The value is never read from the query string.
/// </summary>
public static class LiveChatEmbeddingSiteCapture
{
    public const string CookieName = "Sufi.LiveChat.EmbedSite";

    public static void Apply(HttpContext context, LiveChatEmbeddingSiteContext? site)
    {
        var path = context.Request.Path.Value;
        var requestHost = $"{context.Request.Scheme}://{context.Request.Host.Value}";
        var console = ConsoleOrigin(context) ?? requestHost;
        string? origin;

        if (LiveChatEmbedOriginPolicy.IsVisitorChatPage(path))
        {
            origin = OriginFromReferer(context.Request.Headers.Referer.ToString());
            context.Response.Cookies.Append(CookieName, origin ?? string.Empty, new CookieOptions
            {
                HttpOnly = true,
                Secure = context.Request.IsHttps,
                SameSite = SameSiteMode.Lax,
                Path = "/"
            });
        }
        else if (LiveChatEmbedOriginPolicy.IsVisitorApi(path) || LiveChatEmbedOriginPolicy.IsChatHub(path))
        {
            origin = LiveChatEmbedOriginPolicy.TryNormalizeHttpOrigin(context.Request.Headers.Origin.ToString());
        }
        else if (context.Request.Cookies.TryGetValue(CookieName, out var saved))
        {
            origin = string.IsNullOrEmpty(saved)
                ? null
                : LiveChatEmbedOriginPolicy.TryNormalizeHttpOrigin(saved);
        }
        else
        {
            return;
        }

        site?.Capture(origin, requestHost, console);
    }

    public static string? OriginFromReferer(string? referer)
    {
        if (string.IsNullOrWhiteSpace(referer) ||
            !Uri.TryCreate(referer.Trim(), UriKind.Absolute, out var uri) ||
            !uri.IsAbsoluteUri)
        {
            return null;
        }

        return LiveChatEmbedOriginPolicy.TryNormalizeHttpOrigin(uri.GetLeftPart(UriPartial.Authority));
    }

    public static string? ConsoleOrigin(HttpContext context)
    {
        var configuration = context.RequestServices.GetService<IConfiguration>();
        return LiveChatEmbedOriginPolicy.TryNormalizeHttpOrigin(configuration?["App:SelfUrl"]);
    }
}
