using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Tests;

public class AssistantLauncherFocusTests
{
    [Theory]
    [InlineData(390, true)]
    [InlineData(767, true)]
    [InlineData(768, true)]
    [InlineData(769, false)]
    [InlineData(820, false)]
    [InlineData(1024, false)]
    [InlineData(1280, false)]
    public void Phone_shell_includes_768px(int width, bool phoneShell)
    {
        Assert.Equal(768, AssistantLauncherFocus.WideShellMinWidthPx);
        Assert.Equal(phoneShell, AssistantLauncherFocus.IsPhoneShell(width));
    }

    [Fact]
    public void Suppressed_launcher_rule_is_inside_the_768_phone_query()
    {
        var css = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public/Components/HooshvareChatWidget.razor.css");
        var phone = MediaBlock(css, "@media (max-width: 768px)");
        var beforePhone = css[..css.IndexOf("@media (max-width: 768px)", StringComparison.Ordinal)];

        Assert.Contains("hooshvare-chat-widget__launcher--suppressed", phone, StringComparison.Ordinal);
        Assert.DoesNotContain("hooshvare-chat-widget__launcher--suppressed", beforePhone, StringComparison.Ordinal);
        Assert.Contains("inset-inline-end: max(1.25rem, env(safe-area-inset-left, 0px), env(safe-area-inset-right, 0px));", css, StringComparison.Ordinal);
        Assert.DoesNotContain(":dir(rtl)", css, StringComparison.Ordinal);
    }

    [Fact]
    public void Script_hides_the_launcher_only_inside_max_width_768()
    {
        var script = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public/wwwroot/hooshvare-assistant-safe-area.js");

        Assert.Contains("const phoneMedia = \"(max-width: 768px)\";", script, StringComparison.Ordinal);
        Assert.Contains("isPhoneWidth() && isPageEditable(active, root)", script, StringComparison.Ordinal);
        Assert.Contains("matchMedia(phoneMedia)", script, StringComparison.Ordinal);
        Assert.Contains(".sb-code-editor", script, StringComparison.Ordinal);
        Assert.Contains("textarea", script, StringComparison.Ordinal);
        Assert.Contains("setTimeout", script, StringComparison.Ordinal);
        Assert.Contains("pending.catch(", script, StringComparison.Ordinal);
        Assert.Contains("if (hide === lastHide)", script, StringComparison.Ordinal);
        Assert.Contains("addEventListener(\"change\", onShellChange)", script, StringComparison.Ordinal);
        Assert.Contains("orientationchange", script, StringComparison.Ordinal);
        Assert.Contains("visualViewport", script, StringComparison.Ordinal);
        Assert.Contains("--sufi-keyboard-inset", script, StringComparison.Ordinal);
    }

    [Fact]
    public void Phone_panel_rises_with_the_keyboard_and_the_document_opts_into_cover()
    {
        var css = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public/Components/HooshvareChatWidget.razor.css");
        var phone = MediaBlock(css, "@media (max-width: 768px)");
        var app = Read("hosts/SufiChane.SufiPlatform/src/SufiChane.SufiPlatform.Blazor.WebApp/App.razor");
        var viewport = Read("independent-projects/sufi-theme/src/SufiChain.SufiTheme.Blazor/wwwroot/sufi-theme-viewport.js");

        Assert.Contains("var(--sufi-keyboard-inset, 0px)", phone, StringComparison.Ordinal);
        Assert.Contains("viewport-fit=cover", app, StringComparison.Ordinal);
        Assert.Contains("orientationchange", viewport, StringComparison.Ordinal);
        Assert.Contains("window.innerWidth <= (bp || 768)", viewport, StringComparison.Ordinal);
    }

    [Fact]
    public void Escape_inside_a_nested_menu_does_not_close_the_panel()
    {
        var script = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public/wwwroot/hooshvare-assistant-safe-area.js");
        var widget = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public/Components/HooshvareChatWidget.razor.cs");

        Assert.Contains("[role=\"menu\"]", script, StringComparison.Ordinal);
        Assert.Contains("root.__sufiAssistantNestedDismiss = inNested", script, StringComparison.Ordinal);
        Assert.Contains("new MouseEvent(\"click\"", script, StringComparison.Ordinal);
        Assert.DoesNotContain("root.__sufiAssistantNestedDismiss = true", script, StringComparison.Ordinal);
        Assert.Contains("export function consumeNestedDismiss", script, StringComparison.Ordinal);
        Assert.Contains("consumeNestedDismiss", widget, StringComparison.Ordinal);
        Assert.Contains("NestedLayerHandledDismissAsync", widget, StringComparison.Ordinal);
        Assert.True(AssistantLauncherFocus.IsDismissKey("Escape"));
        Assert.False(AssistantLauncherFocus.IsDismissKey("Enter"));
    }

    [Fact]
    public void Landscape_rule_starts_at_769_and_uses_the_wide_toast_offset()
    {
        var theme = Read("independent-projects/sufi-theme/src/SufiChain.SufiTheme.Blazor/wwwroot/sufi-theme.css");
        var landscape = MediaBlock(theme, "@media (min-width: 769px) and (max-width: 932px) and (max-height: 500px)");

        Assert.DoesNotContain("@media (max-width: 932px) and (max-height: 500px)", theme, StringComparison.Ordinal);
        Assert.Contains("--sufi-assistant-toast-bottom", landscape, StringComparison.Ordinal);
        Assert.Contains("--sufi-phone-content-bottom", theme, StringComparison.Ordinal);
        Assert.Contains("MobileBreakpointPx = 768", Read("independent-projects/sufi-theme/src/SufiChain.SufiTheme.Blazor/Layouts/DualSidebarLayout.razor"), StringComparison.Ordinal);
    }

    [Fact]
    public void Layout_script_counts_768_as_phone()
    {
        var viewport = Read("independent-projects/sufi-theme/src/SufiChain.SufiTheme.Blazor/wwwroot/sufi-theme-viewport.js");
        var theme = Read("independent-projects/sufi-theme/src/SufiChain.SufiTheme.Blazor/wwwroot/sufi-theme.css");

        Assert.Contains("window.innerWidth <= (bp || 768)", viewport, StringComparison.Ordinal);
        Assert.DoesNotContain("window.innerWidth < (bp || 768)", viewport, StringComparison.Ordinal);
        Assert.Contains("768px counts as phone", theme, StringComparison.Ordinal);
        Assert.True(AssistantLauncherFocus.IsPhoneShell(768));
        Assert.False(AssistantLauncherFocus.IsPhoneShell(769));
    }

    [Fact]
    public void Phone_toast_offset_includes_the_settings_toast()
    {
        var theme = Read("independent-projects/sufi-theme/src/SufiChain.SufiTheme.Blazor/wwwroot/sufi-theme.css");
        var phone = string.Concat(AllMediaBlocks(theme, "@media (max-width: 768px)"));

        Assert.Contains(".sb-settings-toast", phone, StringComparison.Ordinal);
        Assert.Contains("inset-block-end: var(--sufi-phone-content-bottom);", phone, StringComparison.Ordinal);
    }

    [Fact]
    public void Open_desktop_panel_lifts_bottom_toasts_above_the_composer()
    {
        var theme = Read("independent-projects/sufi-theme/src/SufiChain.SufiTheme.Blazor/wwwroot/sufi-theme.css");
        var desktop = MediaBlock(theme, "@media (min-width: 769px)");

        Assert.Contains("--sufi-assistant-open-toast-bottom", theme, StringComparison.Ordinal);
        Assert.Contains("hooshvare-chat-widget__panel:not([hidden])", desktop, StringComparison.Ordinal);
        Assert.Contains("bottom: var(--sufi-assistant-open-toast-bottom);", desktop, StringComparison.Ordinal);
    }

    [Fact]
    public void Phone_bottom_nav_keeps_both_logical_insets()
    {
        var layout = Read("independent-projects/sufi-theme/src/SufiChain.SufiTheme.Blazor/Layouts/MobileLayout.razor.css");
        var menu = RuleBlock(layout, ".sufi-mobile-layout ::deep .sufi-mobile-bottom-menu");

        Assert.Contains("inset-inline-start: 0;", menu, StringComparison.Ordinal);
        Assert.Contains("inset-inline-end: 0;", menu, StringComparison.Ordinal);
        Assert.DoesNotContain("left:", menu, StringComparison.Ordinal);
        Assert.DoesNotContain("right:", menu, StringComparison.Ordinal);
    }

    [Fact]
    public void Users_page_hosts_the_assistant_and_project_settings_does_not()
    {
        var users = Read("sufi-platform/modules/identity/src/SufiChain.SufiPlatform.Identity.Blazor/Pages/UserManagement.razor");
        var settings = Read("modules/helpdesk/src/SufiChain.SufiPlatform.HelpDesk.Blazor/Pages/Projects/ProjectSettings.razor");

        Assert.Contains("ReadOnlyHooshvareDrawer", users, StringComparison.Ordinal);
        Assert.DoesNotContain("ReadOnlyHooshvareDrawer", settings, StringComparison.Ordinal);
        Assert.DoesNotContain("HooshvareChatWidget", settings, StringComparison.Ordinal);
    }

    private static string MediaBlock(string css, string header)
    {
        return AllMediaBlocks(css, header).First();
    }

    private static IEnumerable<string> AllMediaBlocks(string css, string header)
    {
        var found = false;
        var searchFrom = 0;
        while (true)
        {
            var start = css.IndexOf(header, searchFrom, StringComparison.Ordinal);
            if (start < 0)
            {
                break;
            }

            found = true;
            var block = RuleBlock(css[start..], header);
            yield return block;
            searchFrom = start + block.Length;
        }

        Assert.True(found, header);
    }

    private static string RuleBlock(string css, string header)
    {
        var start = css.IndexOf(header, StringComparison.Ordinal);
        Assert.True(start >= 0, header);
        var open = css.IndexOf('{', start);
        Assert.True(open >= 0, header);
        var depth = 0;
        for (var i = open; i < css.Length; i++)
        {
            if (css[i] == '{')
            {
                depth++;
            }
            else if (css[i] == '}')
            {
                depth--;
                if (depth == 0)
                {
                    return css[start..(i + 1)];
                }
            }
        }

        throw new InvalidOperationException(header);
    }

    private static string Read(string relativePath)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, relativePath);
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relativePath);
    }
}
