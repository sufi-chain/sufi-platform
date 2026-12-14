using System.IO;
using System.Linq;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase;

/// <summary>
/// I18N-14. Public fa pages use the panel Persian font variable, and the theme ships Vazirmatn.
/// </summary>
public class KbPublicPersianFontTests
{
    [Fact]
    public void Public_kb_layout_uses_the_panel_farsi_font_for_fa()
    {
        var root = PlatformRoot();
        var css = File.ReadAllText(Path.Combine(
            root,
            "modules/helpdesk/src/SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Blazor.Public/wwwroot/knowledge-base-public.css"));
        var layout = File.ReadAllText(Path.Combine(
            root,
            "modules/helpdesk/src/SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Blazor.Public/Layouts/KnowledgeBasePublicLayout.razor"));

        layout.ShouldContain("lang=\"@DocumentLanguage\"");
        css.ShouldContain(".kb-public-layout:lang(fa)");
        css.ShouldContain(".kb-public-layout:lang(ar)");
        css.ShouldContain("font-family: var(--sb-font-family-farsi);");
        css.ShouldNotContain("Tahoma");
    }

    [Fact]
    public void Theme_stylesheet_loads_vazirmatn()
    {
        var root = PlatformRoot();
        var css = File.ReadAllText(Path.Combine(
            root,
            "framework/SufiChain.SufiTheme.Blazor/wwwroot/sufi-theme.css"));
        var font = Path.Combine(
            root,
            "framework/SufiChain.SufiTheme.Blazor/wwwroot/fonts/vazirmatn/vazirmatn-arabic-400.woff2");

        css.ShouldContain("font-family: \"Vazirmatn\"");
        css.ShouldContain("fonts/vazirmatn/vazirmatn-arabic-400.woff2");
        css.ShouldContain("font-display: swap");
        css.ShouldContain(":lang(fa)");
        css.ShouldContain("--sb-font-family-farsi:");

        var header = File.ReadAllBytes(font).Take(4).ToArray();
        header.ShouldBe(new byte[] { (byte)'w', (byte)'O', (byte)'F', (byte)'2' });
    }

    [Fact]
    public void Cms_and_live_chat_use_the_same_language_switch()
    {
        var root = PlatformRoot();
        var cms = File.ReadAllText(Path.Combine(
            root,
            "modules/cms/src/SufiChain.SufiPlatform.SufiCMS.Public.Blazor/wwwroot/cms-public-fonts.css"));
        var chat = File.ReadAllText(Path.Combine(
            root,
            "modules/helpdesk/src/SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor/Pages/Public/VisitorChat.razor"));
        var chatCss = File.ReadAllText(Path.Combine(
            root,
            "modules/helpdesk/src/SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor/Pages/Public/VisitorChat.razor.css"));

        cms.ShouldContain(".cms-site:lang(fa)");
        cms.ShouldContain("font-family: var(--sb-font-family-farsi);");
        chat.ShouldContain("lang=\"@VisitorLanguage\"");
        chatCss.ShouldContain(".livechat-visitor-shell:lang(fa)");
        chatCss.ShouldContain("font-family: var(--sb-font-family-farsi);");
    }

    private static string PlatformRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var theme = Path.Combine(dir.FullName, "framework", "SufiChain.SufiTheme.Blazor", "wwwroot", "sufi-theme.css");
            var helpdesk = Path.Combine(dir.FullName, "modules", "helpdesk");
            if (File.Exists(theme) && Directory.Exists(helpdesk))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate the sufi-platform root from the test output directory.");
    }
}
