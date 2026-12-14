using SufiChain.SufiPlatform.Testing;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Tests;

/// <summary>
/// V49 shared mobile chat: viewport, scroll containment, bubble wrap, keyboard inset.
/// There is no JS test runner for these scripts. The source pins the re-pin rules.
/// </summary>
public class MobileChatSharedTests
{
    [Fact]
    public void HostViewport_ResizesContent_AndKeepsCover()
    {
        var app = SourceTree.ReadChain("hosts/SufiChane.SufiPlatform/src/SufiChane.SufiPlatform.Blazor.WebApp/App.razor");
        Assert.Contains("interactive-widget=resizes-content", app, StringComparison.Ordinal);
        Assert.Contains("viewport-fit=cover", app, StringComparison.Ordinal);
        Assert.DoesNotContain("user-scalable=no", app, StringComparison.Ordinal);
        Assert.DoesNotContain("maximum-scale=1", app, StringComparison.Ordinal);

        var cms = SourceTree.ReadChain("hosts/SufiChain.SufiPlatform.PublicHost/src/SufiChain.SufiPlatform.PublicHost/Rendering/CmsDocumentRenderer.cs");
        Assert.Contains("interactive-widget=resizes-content", cms, StringComparison.Ordinal);
        Assert.Contains("viewport-fit=cover", cms, StringComparison.Ordinal);
    }

    [Fact]
    public void Timeline_ContainsOverscroll_AndBubblesWrap()
    {
        var css = Read("modules/com/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public/Components/ChatMessageTimeline.razor.css");
        Assert.Contains("overscroll-behavior: contain", css, StringComparison.Ordinal);
        Assert.Contains("overflow-anchor: none", css, StringComparison.Ordinal);
        Assert.Contains("overflow-wrap: anywhere", css, StringComparison.Ordinal);
    }

    [Fact]
    public void Composer_LiftsWithKeyboardInset()
    {
        var css = Read("modules/com/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public/Components/ChatComposer.razor.css");
        Assert.Contains("--sufi-keyboard-inset", css, StringComparison.Ordinal);
    }

    [Fact]
    public void TimelineScript_PinsFirstOverflow_AndOrientation_OnlyNearBottom()
    {
        var script = Read("modules/com/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public/wwwroot/js/chat-message-timeline.js");
        Assert.Contains("firstOverflow_notScrolledUp_pinsToNewest", script, StringComparison.Ordinal);
        Assert.Contains("orientationChange_atBottom_keepsNewestInView", script, StringComparison.Ordinal);
        Assert.Contains("userScrolledUp_newMessage_doesNotYank", script, StringComparison.Ordinal);
    }

    [Fact]
    public void KeyboardInsetModule_UsesTheSame150PxThreshold()
    {
        var module = Read("modules/com/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public/wwwroot/js/sufi-keyboard-inset.js");
        Assert.Contains("150", module, StringComparison.Ordinal);
        Assert.Contains("--sufi-keyboard-inset", module, StringComparison.Ordinal);

        var hooshvare = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public/wwwroot/hooshvare-assistant-safe-area.js");
        Assert.Contains("keyboardInsetMinPx = 150", hooshvare, StringComparison.Ordinal);
        Assert.Contains("--sufi-keyboard-inset", hooshvare, StringComparison.Ordinal);
    }

    private static string Read(string relative)
    {
        try
        {
            return SourceTree.ReadPlatform(relative);
        }
        catch (FileNotFoundException) when (relative.Contains("modules/com/", StringComparison.Ordinal))
        {
            return SourceTree.ReadPlatform(relative.Replace("modules/com/", "modules/suficom/", StringComparison.Ordinal));
        }
    }
}
