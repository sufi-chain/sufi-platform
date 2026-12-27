using System;
using System.Web;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor.Pages.Public;

/// <summary>
/// Reads the host page's light/dark choice from the widget iframe URL (<c>?theme=dark|light</c>, #464).
/// Anything else means "no host preference" and the visitor's app theme applies.
/// </summary>
public static class LiveChatEmbedTheme
{
    public static bool? ParseIsDark(string? uri)
    {
        if (string.IsNullOrWhiteSpace(uri))
        {
            return null;
        }

        var queryStart = uri.IndexOf('?');
        if (queryStart < 0)
        {
            return null;
        }

        var value = HttpUtility.ParseQueryString(uri[(queryStart + 1)..])["theme"];
        if (string.Equals(value, "dark", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (string.Equals(value, "light", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return null;
    }

    /// <summary>
    /// Sanitized embed palette from <c>lcPrimary</c>, <c>lcText</c>, <c>lcAccent</c>, <c>lcBg</c>, <c>lcSurface</c>.
    /// Invalid colours are null. An empty query is null.
    /// </summary>
    public static LiveChatEmbedPalette? ParsePalette(string? uri)
    {
        if (string.IsNullOrWhiteSpace(uri))
        {
            return null;
        }

        var queryStart = uri.IndexOf('?');
        if (queryStart < 0)
        {
            return null;
        }

        var query = HttpUtility.ParseQueryString(uri[(queryStart + 1)..]);
        var palette = new LiveChatEmbedPalette
        {
            Primary = LiveChatBrandColor.Normalize(query["lcPrimary"]),
            Text = LiveChatBrandColor.Normalize(query["lcText"]),
            Accent = LiveChatBrandColor.Normalize(query["lcAccent"]),
            Background = LiveChatBrandColor.Normalize(query["lcBg"]),
            Surface = LiveChatBrandColor.Normalize(query["lcSurface"])
        };

        if (palette.Primary is null && palette.Text is null && palette.Accent is null &&
            palette.Background is null && palette.Surface is null)
        {
            return null;
        }

        return palette;
    }
}
