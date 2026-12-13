using Xunit;

namespace SufiChain.SufiTheme.Tests;

public class NavigationLandmarkTests
{
    [Fact]
    public void SufiIconRail_Nav_HasAccessibleName()
    {
        var source = File.ReadAllText(ThemeCssFiles.Find("framework/SufiChain.SufiTheme.Blazor/Components/Layout/SufiIconRail.razor"));
        Assert.Contains("aria-label=\"@EffectiveAriaLabel\"", source);
        Assert.Contains("Nav:MainMenu", source);
    }

    [Fact]
    public void SufiSidebar_Nav_HasAccessibleName()
    {
        var sidebar = File.ReadAllText(ThemeCssFiles.Find("framework/SufiChain.SufiTheme.Blazor/Components/Layout/SufiSidebar.razor"));
        var panel = File.ReadAllText(ThemeCssFiles.Find("framework/SufiChain.SufiTheme.Blazor/Components/Layout/SufiExpandPanel.razor"));
        Assert.Contains("Nav:SectionMenu", sidebar);
        Assert.Contains("Nav:SectionMenu", panel);
        Assert.DoesNotContain("Nav:MainMenu", panel);
    }

    [Fact]
    public void Desktop_HidesInactiveMobileNav()
    {
        var css = File.ReadAllText(ThemeCssFiles.Find("framework/SufiChain.SufiTheme.Blazor/wwwroot/sufi-theme.css"));
        var marker = css.IndexOf(".sufi-mobile-bottom-menu--responsive", StringComparison.Ordinal);
        var media = css.IndexOf("@media (max-width: 768px)", marker, StringComparison.Ordinal);
        var rule = css[marker..media];
        Assert.Contains("display: none", rule);
        var layout = File.ReadAllText(ThemeCssFiles.Find("framework/SufiChain.SufiTheme.Blazor/Layouts/DualSidebarLayout.razor"));
        Assert.Contains("sufi-mobile-bottom-menu--responsive", layout);
    }
}
