using System.Text.Json;
using System.Text.RegularExpressions;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor.Pages.Public;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.Blazor.Tests;

/// <summary>
/// #464: LiveChat widget redesign, in-iframe fixes as the default for every tenant
/// (localized chrome, ready/timeout/retry, single header, one empty state, no site footer, host theme).
/// </summary>
public class LiveChatWidgetRedesignTests
{
    private const string Project = "SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor";
    private const string SharedProject = "SufiChain.SufiPlatform.SufiWorks.LiveChat.Domain.Shared";

    private static string WidgetJs => Read(Project, "wwwroot", "js", "livechat-widget.js");
    private static string EmbedJs => Read(Project, "wwwroot", "js", "livechat-embed.js");
    private static string VisitorChatRazor => Read(Project, "Pages", "Public", "VisitorChat.razor");

    [Fact]
    public void Widget_defaults_have_no_hard_coded_english_title_or_label()
    {
        var defaults = Regex.Match(WidgetJs, @"var DEFAULTS = \{(?<body>[^}]*)\}").Groups["body"].Value;
        defaults.ShouldContain("launcherLabel: null");
        defaults.ShouldContain("headerTitle: null");
        defaults.ShouldNotContain("\"Support\"");
        defaults.ShouldNotContain("\"Chat\"");
    }

    [Theory]
    [InlineData("در حال بارگذاری گفت‌وگو…")]
    [InlineData("بستن گفت‌وگو")]
    [InlineData("گفت‌وگو بارگذاری نشد.")]
    [InlineData("تلاش دوباره")]
    [InlineData("گفت‌وگو با پشتیبانی")]
    public void Widget_has_persian_chrome_strings(string text)
    {
        WidgetJs.ShouldContain(text);
    }

    [Fact]
    public void Widget_chrome_uses_localized_strings()
    {
        var js = WidgetJs;
        js.ShouldContain("loadingText.textContent = cfg.strings.loading;");
        js.ShouldContain("closeBtn.setAttribute(\"aria-label\", cfg.strings.close);");
        js.ShouldContain("retryBtn.textContent = cfg.strings.retry;");
        js.ShouldContain("loading.setAttribute(\"role\", \"status\");");
        // The English strings exist only in the "en" table, not as inline literals in the DOM code.
        Regex.Matches(js, "Loading chat…").Count.ShouldBe(1);
        js.ShouldNotContain("\"Close chat\");");
    }

    [Fact]
    public void Widget_waits_for_ready_message_with_timeout_and_retry()
    {
        var js = WidgetJs;
        js.ShouldContain("loadTimeoutMs: 15000");
        js.ShouldMatch(@"setTimeout\(function \(\) \{\s*if \(state === ""loading""\) \{\s*showError\(\);");
        js.ShouldContain("retryBtn.addEventListener(\"click\", startLoad);");
        js.ShouldMatch(@"type === MSG_READY && state !== ""ready""\) \{\s*showReady\(\);");
        js.ShouldMatch(@"type === MSG_CLOSE\) \{\s*closePanel\(\);");
        // Only trust messages from our own iframe and its origin (works cross-origin).
        js.ShouldContain("event.source !== frame.contentWindow");
        js.ShouldContain("event.origin !== frameOrigin");
        // The bare iframe load event must no longer reveal the frame: a blocked frame also fires load.
        js.ShouldNotMatch(@"frame\.addEventListener\(\s*""load""");
    }

    [Fact]
    public void Ready_hides_the_host_header_so_only_the_iframe_header_shows()
    {
        var showReady = Regex.Match(WidgetJs, @"function showReady\(\) \{(?<body>[\s\S]*?)\r?\n    \}").Groups["body"].Value;
        showReady.ShouldContain("bar.hidden = true;");
        showReady.ShouldContain("frame.hidden = false;");
    }

    [Fact]
    public void Iframe_and_widget_agree_on_message_types()
    {
        WidgetJs.ShouldContain("var MSG_READY = \"sufi-lc:ready\";");
        WidgetJs.ShouldContain("var MSG_CLOSE = \"sufi-lc:close\";");
        EmbedJs.ShouldContain("post(\"sufi-lc:ready\")");
        EmbedJs.ShouldContain("post(\"sufi-lc:close\")");
        EmbedJs.ShouldContain("export function notifyReady()");
        EmbedJs.ShouldContain("export function requestClose()");
    }

    [Fact]
    public void Visitor_chat_uses_footerless_layout_one_empty_state_and_close_button()
    {
        var razor = VisitorChatRazor;
        razor.ShouldContain("@layout LiveChatEmbedLayout");
        razor.ShouldNotContain("@layout EmptyLayout");
        razor.ShouldNotContain("livechat-visitor-shell__empty-hint");
        razor.ShouldNotContain("LiveChat:NoMessagesYet");
        razor.ShouldContain("aria-label=\"@L[\"LiveChat:CloseChat\"]\"");
        razor.ShouldContain("@onclick=\"RequestHostCloseAsync\"");
        razor.ShouldContain("@if (ShowOfflineNote)");
    }

    [Fact]
    public void Embed_layout_has_no_site_footer_or_version()
    {
        var layout = Read(Project, "Pages", "Public", "LiveChatEmbedLayout.razor");
        layout.ShouldContain("@Body");
        layout.ShouldNotContain("sufi-footer");
        layout.ShouldNotContain("SufiFooterCopyright");
    }

    [Theory]
    [InlineData("fa", "LiveChat:CloseChat", "بستن گفت‌وگو")]
    [InlineData("en", "LiveChat:CloseChat", "Close chat")]
    [InlineData("fa", "LiveChat:OfflineNote", "الان آنلاین نیستیم. پیامتان را بگذارید؛ در اولین فرصت جواب می‌دهیم.")]
    public void Localization_has_widget_keys(string culture, string key, string expected)
    {
        using var doc = JsonDocument.Parse(Read(SharedProject, "Localization", "LiveChat", culture + ".json"));
        doc.RootElement.GetProperty("texts").GetProperty(key).GetString().ShouldBe(expected);
    }

    [Theory]
    [InlineData("https://x.test/support/chat?embedToken=a&theme=dark", true)]
    [InlineData("https://x.test/support/chat?theme=DARK&embedToken=a", true)]
    [InlineData("https://x.test/support/chat?embedToken=a&theme=light", false)]
    public void Embed_theme_reads_host_choice(string uri, bool dark)
    {
        LiveChatEmbedTheme.ParseIsDark(uri).ShouldBe(dark);
    }

    [Theory]
    [InlineData("https://x.test/support/chat?embedToken=a")]
    [InlineData("https://x.test/support/chat?embedToken=a&theme=blue")]
    [InlineData("https://x.test/support/chat")]
    [InlineData(null)]
    public void Embed_theme_without_host_choice_is_null(string? uri)
    {
        LiveChatEmbedTheme.ParseIsDark(uri).ShouldBeNull();
    }

    private static string Read(string project, params string[] parts)
    {
        var relative = Path.Combine(parts);
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, "src", project, relative);
            if (File.Exists(candidate)) return File.ReadAllText(candidate);
            dir = dir.Parent;
        }
        throw new FileNotFoundException(relative);
    }
}
