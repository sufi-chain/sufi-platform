using Shouldly;
using SufiChain.SufiPlatform.SufiCMS;
using SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Rendering;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Tests;

public class LiveChatLauncherTests
{
    [Fact]
    public void Render_SiteEmbedsWidget_NoLauncher()
    {
        LiveChatPublicLauncherMarkup.ShouldRender(
                featureEnabled: true,
                isPublicRoot: true,
                "<script src=\"livechat-widget.js\"></script>")
            .ShouldBeFalse();
    }

    [Fact]
    public void Render_LauncherToggleOff_NoLauncher()
    {
        LiveChatPublicLauncherMarkup.ShouldRender(featureEnabled: false, isPublicRoot: true).ShouldBeFalse();
    }

    [Fact]
    public void Render_Default_LauncherHrefUsesExpectedHost()
    {
        LiveChatPublicLauncherMarkup.Href("https://demo.example", "https://console.example")
            .ShouldBe("https://demo.example/support/chat");
        LiveChatPublicLauncherMarkup.Href(null, "https://console.example")
            .ShouldBe("https://console.example/support/chat");
    }

    [Fact]
    public void Fa_label_uses_zwnj()
    {
        var label = LiveChatPublicLauncherMarkup.Label("fa");
        label.ShouldBe("گفت\u200cوگو با پشتیبانی");
        label.ShouldContain("\u200c");
    }

    [Fact]
    public void Site_code_embed_is_detected()
    {
        LiveChatWidgetEmbed.Contains("var s=document.createElement('script');s.src='/livechat-widget.js';")
            .ShouldBeTrue();
        LiveChatWidgetEmbed.Contains("console.log('ready')").ShouldBeFalse();
    }
}
