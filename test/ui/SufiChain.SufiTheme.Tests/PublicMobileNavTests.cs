using Xunit;

namespace SufiChain.SufiTheme.Tests;

public class PublicMobileNavTests
{
    [Fact]
    public void PublicMobileNav_OpensAsOverlayPanel()
    {
        var css = File.ReadAllText(ThemeCssFiles.Find("framework/SufiChain.SufiTheme.Blazor/wwwroot/public-site-layout.css"));
        Assert.DoesNotContain("display: contents", css);
        Assert.Contains("position: absolute", css);
        Assert.Contains("top: 100%", css);
    }
}
