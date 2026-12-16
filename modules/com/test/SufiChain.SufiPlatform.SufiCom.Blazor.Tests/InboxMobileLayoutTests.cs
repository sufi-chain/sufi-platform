using SufiChain.SufiPlatform.Testing;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Tests;

public class InboxMobileLayoutTests
{
    [Fact]
    public void Mobile_inbox_list_reserves_space_for_floating_buttons()
    {
        var css = SourceTree.ReadPlatform(
            "modules/com/src/SufiChain.SufiPlatform.SufiCom.Blazor/Pages/Inbox.razor.css");
        var start = css.IndexOf("@media (max-width: 640px)", StringComparison.Ordinal);
        Assert.True(start > 0);
        var block = css[start..];
        Assert.Contains(".inbox-center__list", block);
        Assert.Contains("padding-bottom: var(--sufi-phone-content-bottom", block);
        Assert.Contains("overflow-wrap: anywhere", css);
        Assert.Contains("white-space: normal", css);
    }
}
