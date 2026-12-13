using Xunit;

namespace SufiChain.SufiTheme.Tests;

public class BottomTabBarTests
{
    [Fact]
    public void BottomTabBar_HidesTheScrollbar()
    {
        var css = File.ReadAllText(ThemeCssFiles.Find("src/SufiChain.SufiTheme.Blazor/wwwroot/sufi-theme.css"));
        Assert.Contains("scrollbar-width: none", css);
        Assert.Contains(".sufi-mobile-bottom-menu__items::-webkit-scrollbar", css);
    }
}
