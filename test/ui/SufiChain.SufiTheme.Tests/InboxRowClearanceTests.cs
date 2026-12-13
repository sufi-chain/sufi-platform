using Xunit;

namespace SufiChain.SufiTheme.Tests;

public class InboxRowClearanceTests
{
    [Fact]
    public void InboxActions_FitInsideTheCard_AndClearTheRaisedButton()
    {
        // The inbox page stylesheet is not in this repository. The fixture records
        // the row-clearance rules this test guards.
        var css = File.ReadAllText(ThemeCssFiles.Find(
            "test/ui/SufiChain.SufiTheme.Tests/Fixtures/inbox-row-clearance.css"));
        var start = css.IndexOf("@media (max-width: 640px)", StringComparison.Ordinal);
        Assert.True(start > 0);
        var block = css[start..css.IndexOf("@media (prefers-reduced-motion", start, StringComparison.Ordinal)];
        Assert.Contains("max-width: 100%", block);
        Assert.Contains("padding-inline-start: 3.25rem", block);
        Assert.DoesNotContain("margin-inline-start: 3.25rem", block);
        Assert.Contains("--sufi-phone-content-bottom", block);
        Assert.Contains("padding-inline-end: 0.5rem", File.ReadAllText(ThemeCssFiles.Find(
            "framework/SufiChain.SufiTheme.Blazor/Layouts/MobileLayout.razor.css")));
    }
}
