using Xunit;

namespace SufiChain.SufiTheme.Tests;

public class ReducedMotionTests
{
    [Fact]
    public void ReducedMotion_ThemeSidebarAndDrawers_NoTransition()
    {
        var css = File.ReadAllText(ThemeCssFiles.Find("framework/SufiChain.SufiTheme.Blazor/wwwroot/sufi-theme.css"));
        var start = css.LastIndexOf("@media (prefers-reduced-motion: reduce)", StringComparison.Ordinal);
        Assert.True(start > 0);
        var block = css[start..];
        Assert.Contains(".sufi-dual-sidebar", block);
        Assert.Contains(".sufi-dual-sidebar__panel", block);
        Assert.Contains(".sufi-sidebar", block);
        Assert.Contains("transition: none !important", block);
    }
}
