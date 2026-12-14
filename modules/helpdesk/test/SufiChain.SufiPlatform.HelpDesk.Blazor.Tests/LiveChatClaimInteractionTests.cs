using Microsoft.JSInterop;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor.Pages.Admin.Console;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor.Tests;

public class LiveChatClaimInteractionTests
{
    [Fact]
    public void Claim_click_does_not_also_open_the_row()
    {
        LiveChatClaimInteraction.RowShouldSelect(claimOwnsTheClick: true).ShouldBeFalse();
        LiveChatClaimInteraction.RowShouldSelect(claimOwnsTheClick: false).ShouldBeTrue();
    }

    [Fact]
    public void A_javascript_scroll_failure_does_not_escape_the_circuit()
    {
        LiveChatClaimInteraction.ScrollFailureIsBenign(new JSException("SufiBlazor.dom.scrollIntoView is not a function"))
            .ShouldBeTrue();
        LiveChatClaimInteraction.ScrollFailureIsBenign(new InvalidOperationException("interop not ready"))
            .ShouldBeTrue();
        LiveChatClaimInteraction.ScrollFailureIsBenign(new JSDisconnectedException("circuit gone"))
            .ShouldBeTrue();
        LiveChatClaimInteraction.ScrollFailureIsBenign(new InvalidCastException("not a scroll problem"))
            .ShouldBeFalse();
    }
}
