using System.Net;
using SufiChain.SufiPlatform.SufiCMS;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Rendering;

/// <summary>
/// Shared public-root launcher. PublicHost serves <see cref="Path"/>, so the link uses the
/// tenant public origin. It is omitted when the site already embeds livechat-widget.js.
/// </summary>
public static class LiveChatPublicLauncherMarkup
{
    public const string CssClass = "livechat-public-launcher";

    public const string Path = "/support/chat";

    /// <summary>
    /// PublicHost serves <see cref="Path"/>, so the launcher uses the tenant public origin.
    /// The console origin is only a fallback when no public origin is configured.
    /// </summary>
    public static string Href(string? publicOrigin, string? consoleOrigin)
    {
        var origin = AbsoluteOrigin(publicOrigin) ?? AbsoluteOrigin(consoleOrigin);
        return origin == null ? Path : origin + Path;
    }

    public static bool ShouldRender(bool featureEnabled, bool isPublicRoot, params string?[] sources) =>
        featureEnabled && isPublicRoot && !LiveChatWidgetEmbed.Contains(sources);

    public static string Anchor(string? culture, string? href = null)
    {
        var target = string.IsNullOrWhiteSpace(href) ? Path : href.Trim();
        return "<a class=\"" + CssClass + "\" href=\"" + WebUtility.HtmlEncode(target)
            + "\" data-livechat-launcher=\"visitor\" style=\"position:fixed;z-index:40;inset-inline-end:calc(1.25rem + env(safe-area-inset-inline-end, 0px));inset-block-end:calc(1.25rem + env(safe-area-inset-bottom, 0px));padding:.75rem 1rem;border-radius:999px;background:#0f6f8c;color:#fff;text-decoration:none\">"
            + WebUtility.HtmlEncode(Label(culture)) + "</a>";
    }

    public static string Label(string? culture)
    {
        var token = string.IsNullOrWhiteSpace(culture)
            ? string.Empty
            : culture.Trim().Split('-', '_')[0];
        return token.ToLowerInvariant() switch
        {
            "fa" => "گفت\u200cوگو با پشتیبانی",
            "ar" => "تحدث مع الدعم",
            "es" => "Chatear con soporte",
            _ => "Chat with support"
        };
    }

    private static string? AbsoluteOrigin(string? origin)
    {
        if (string.IsNullOrWhiteSpace(origin))
        {
            return null;
        }

        var trimmed = origin.Trim().TrimEnd('/');
        if (trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
        {
            return trimmed;
        }

        return null;
    }
}
