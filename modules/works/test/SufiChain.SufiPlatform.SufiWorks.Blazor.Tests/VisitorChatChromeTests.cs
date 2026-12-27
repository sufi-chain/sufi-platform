using System.Text.Json;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Shouldly;
using SufiChain.SufiBlazor.Localization;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor.Components;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor.Pages.Public;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Localization;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.Blazor.Tests;

/// <summary>
/// Visitor chat chrome: handoff sits under the composer, the header expands to the viewport,
/// and the reconnect banner is the themed #components-reconnect-modal.
/// </summary>
public class VisitorChatChromeTests : BunitContext
{
    private const string Project = "SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor";
    private const string SharedProject = "SufiChain.SufiPlatform.SufiWorks.LiveChat.Domain.Shared";

    public VisitorChatChromeTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
        Services.AddSingleton<IStringLocalizer<LiveChatResource>>(new KeyLocalizer<LiveChatResource>());
    }

    [Fact]
    public void Handoff_is_below_the_composer_inside_the_dock()
    {
        var razor = Read(Project, "Pages", "Public", "VisitorChat.razor");
        var composer = razor.IndexOf("livechat-visitor-shell__composer-host", StringComparison.Ordinal);
        var handoff = razor.IndexOf("livechat-visitor-shell__handoff", StringComparison.Ordinal);
        composer.ShouldBeGreaterThan(-1);
        handoff.ShouldBeGreaterThan(composer);
        razor.ShouldContain("OnClick=\"@RequestHumanAsync\"");
        razor.ShouldContain("LiveChat:TalkToPerson");
        razor.ShouldContain("_session.HandoffMode == (int)HandoffMode.Ai");
        razor.ShouldContain("FullWidth=\"true\"");

        var css = Read(Project, "Pages", "Public", "VisitorChat.razor.css");
        css.ShouldContain(".livechat-visitor-shell__handoff");
        css.ShouldContain("min-height: 44px");
        css.ShouldNotContain("#fff");
        css.ShouldNotContain("rgba(");
    }

    [Fact]
    public void Expand_toggle_switches_icon_and_pressed_state()
    {
        var cut = Render<VisitorChatExpandButton>(parameters => parameters
            .Add(component => component.Expanded, false)
            .Add(component => component.Label, "Full page"));

        var button = cut.Find("button.livechat-visitor-shell__expand");
        button.GetAttribute("aria-pressed").ShouldBe("false");
        button.GetAttribute("aria-label").ShouldBe("Full page");
        button.GetAttribute("data-icon").ShouldBe("maximize");

        cut.Render(parameters => parameters
            .Add(component => component.Expanded, true)
            .Add(component => component.Label, "Exit full page"));

        button = cut.Find("button.livechat-visitor-shell__expand");
        button.GetAttribute("aria-pressed").ShouldBe("true");
        button.GetAttribute("aria-label").ShouldBe("Exit full page");
        button.GetAttribute("data-icon").ShouldBe("minimize");

        var css = Read(Project, "Pages", "Public", "VisitorChatExpandButton.razor.css");
        css.ShouldContain("min-width: 44px");
        css.ShouldContain("min-height: 44px");
    }

    [Fact]
    public void Expand_toggle_click_requests_the_opposite_state()
    {
        bool? next = null;
        var cut = Render<VisitorChatExpandButton>(parameters => parameters
            .Add(component => component.Expanded, false)
            .Add(component => component.ExpandedChanged, (bool value) => next = value));

        cut.Find("button").Click();
        next.ShouldBe(true);
    }

    [Fact]
    public void Visitor_header_renders_the_expand_toggle()
    {
        var razor = Read(Project, "Pages", "Public", "VisitorChat.razor");
        razor.ShouldContain("VisitorChatExpandButton");
        razor.ShouldContain("livechat-visitor-shell--expanded");

        var code = Read(Project, "Pages", "Public", "VisitorChat.razor.cs");
        code.ShouldContain("setChatExpanded");
        code.ShouldContain("[JSInvokable]");
        code.ShouldContain("CollapseChatFromHost");
    }

    [Fact]
    public void Reconnect_modal_uses_framework_hooks_and_localized_copy()
    {
        var cut = Render<LiveChatReconnectModal>();
        var banner = cut.Find("#components-reconnect-modal");
        banner.ClassList.ShouldContain("livechat-reconnect-banner");
        cut.Markup.ShouldContain("LiveChat:Reconnecting");
        cut.Markup.ShouldContain("LiveChat:Reconnected");
        cut.Markup.ShouldContain("LiveChat:ReconnectFailed");
        cut.Markup.ShouldContain("LiveChat:ReconnectRejected");
        cut.Markup.ShouldContain("LiveChat:ReconnectPaused");
        cut.Markup.ShouldContain("LiveChat:OfflineReconnecting");
        cut.Find("#components-reconnect-button").TextContent.ShouldContain("LiveChat:ReconnectRetry");
        cut.Find("#components-reload-button").TextContent.ShouldContain("LiveChat:ReconnectReload");
        cut.Find("#components-resume-button").TextContent.ShouldContain("LiveChat:ReconnectResume");
    }

    [Theory]
    [InlineData("fa", "LiveChat:Reconnecting", "در حال اتصال دوباره…")]
    [InlineData("en", "LiveChat:Reconnecting", "Reconnecting…")]
    [InlineData("ar", "LiveChat:Reconnecting", "جارٍ إعادة الاتصال…")]
    [InlineData("es", "LiveChat:Reconnecting", "Reconectando…")]
    [InlineData("fa", "LiveChat:ExpandChat", "نمایش تمام‌صفحه")]
    [InlineData("en", "LiveChat:ExpandChat", "Full page")]
    [InlineData("ar", "LiveChat:ExpandChat", "ملء الشاشة")]
    [InlineData("es", "LiveChat:ExpandChat", "Pantalla completa")]
    [InlineData("fa", "LiveChat:CollapseChat", "بازگشت به اندازهٔ پنجره")]
    [InlineData("en", "LiveChat:CollapseChat", "Exit full page")]
    [InlineData("fa", "LiveChat:TalkToPerson", "گفت‌وگو با پشتیبان")]
    public void Localization_has_reconnect_and_expand_keys(string culture, string key, string expected)
    {
        using var doc = JsonDocument.Parse(Read(SharedProject, "Localization", "LiveChat", culture + ".json"));
        var texts = doc.RootElement.GetProperty("texts");
        texts.GetProperty(key).GetString().ShouldBe(expected);
        texts.GetProperty(key).GetString()!.Contains("گفتگو", StringComparison.Ordinal).ShouldBeFalse();
    }

    [Fact]
    public void Fa_livechat_title_uses_goftogu_not_chat_zende()
    {
        using var doc = JsonDocument.Parse(Read(SharedProject, "Localization", "LiveChat", "fa.json"));
        var texts = doc.RootElement.GetProperty("texts");
        texts.GetProperty("LiveChat").GetString().ShouldBe("گفت‌وگو");
        texts.GetProperty("Menu:LiveChat").GetString().ShouldBe("گفت‌وگو");
        texts.GetProperty("LiveChat").GetString()!.Contains("چت زنده", StringComparison.Ordinal).ShouldBeFalse();
    }

    [Fact]
    public void Embed_script_delays_the_banner_and_retries_when_the_page_returns()
    {
        var js = Read(Project, "wwwroot", "js", "livechat-embed.js");
        js.ShouldContain("RECONNECT_SHOW_DELAY_MS = 1500");
        js.ShouldContain("visibilitychange");
        js.ShouldContain("Blazor.reconnect");
        js.ShouldContain("export function installOfflineBanner()");
        js.ShouldContain("export function setChatExpanded");
        js.ShouldContain("sufi-lc:expand");
        js.ShouldContain("requestFullscreen");
        js.ShouldContain("export function quietReconnectionOptions()");
        js.ShouldContain("keydown");
    }

    [Fact]
    public void Widget_expands_only_when_the_iframe_asks()
    {
        var js = Read(Project, "wwwroot", "js", "livechat-widget.js");
        js.ShouldContain("var MSG_EXPAND = \"sufi-lc:expand\";");
        js.ShouldContain("sufi-lc-root--expanded");
        js.ShouldContain("allowfullscreen");
        js.ShouldMatch(@"type === MSG_CLOSE\) \{\s*closePanel\(\);");

        var css = Read(Project, "wwwroot", "css", "livechat-widget.css");
        css.ShouldContain("sufi-lc-root--expanded");
        css.ShouldContain("100dvh");
        css.ShouldNotContain("@media (max-width: 480px)");
    }

    private static string Read(string project, params string[] parts)
    {
        var relative = Path.Combine(parts);
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, "src", project, relative);
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relative);
    }

    private sealed class KeyLocalizerFactory : IStringLocalizerFactory
    {
        public IStringLocalizer Create(Type resourceSource) => new KeyLocalizer();

        public IStringLocalizer Create(string baseName, string location) => new KeyLocalizer();
    }

    private sealed class KeyLocalizer : IStringLocalizer
    {
        public LocalizedString this[string name] => new(name, name);

        public LocalizedString this[string name, params object[] arguments] => new(name, name);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }

    private sealed class KeyLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name);

        public LocalizedString this[string name, params object[] arguments] => new(name, name);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }
}
