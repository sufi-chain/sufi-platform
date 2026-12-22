using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.UI.Authentication;
using SufiChain.SufiTheme;

namespace SufiChain.SufiTheme.Blazor.Components.Public;

public partial class PublicAuthIsland
{
    private string LoginHref => ToAppHref(AuthenticationOptions.Value.LoginUrl);

    private string ConsoleHref => ToAppHref(ThemeOptions.Value.IconRailHomeUrl);

    private static string ToAppHref(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return "/";
        }

        if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            || url.StartsWith('/'))
        {
            return url;
        }

        return "/" + url.TrimStart('~', '/');
    }
}
