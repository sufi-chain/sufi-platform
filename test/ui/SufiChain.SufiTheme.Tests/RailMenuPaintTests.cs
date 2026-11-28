using Xunit;

namespace SufiChain.SufiTheme.Tests;

public class RailMenuPaintTests
{
    [Fact]
    public void MobileDrawer_Open_SlidesWithoutTransform_AndMenusEscapeTheRail()
    {
        var css = File.ReadAllText(Find("src/SufiChain.SufiTheme.Blazor/wwwroot/sufi-theme.css"));
        var mobile = css[(css.IndexOf("inset, not transform", StringComparison.Ordinal))..];

        var drawer = mobile[..mobile.IndexOf(".sufi-app-shell--dual-sidebar", StringComparison.Ordinal)];
        Assert.Contains("inset-inline-start: 0", drawer);
        Assert.Contains("overflow: visible", drawer);
        Assert.DoesNotContain("translateX", drawer);

        Assert.Contains(".sufi-icon-rail .language-menu.sb-menu", css);
        Assert.Contains(".sufi-icon-rail .sufi-sidebar-user-avatar__menu.sb-menu", css);
        Assert.Contains("position: fixed", css);
    }

    private static string Find(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, relative);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException(relative);
    }
}
