using System.Text.Json;
using Shouldly;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiTheme.Blazor;
using SufiChain.SufiTheme.Blazor.Layouts;
using Xunit;

namespace SufiChain.SufiTheme.Tests;

public class SufiThemeBlazorReviewTests
{
    [Fact]
    public void SufiBlazorTheme_returns_null_for_unknown_layouts_when_fallback_is_disabled()
    {
        var theme = new SufiBlazorTheme();

        theme.GetLayout(StandardLayouts.Application).ShouldBe(typeof(SideMenuLayout));
        theme.GetLayout(StandardLayouts.Account).ShouldNotBeNull();
        theme.GetLayout(StandardLayouts.Empty).ShouldBe(typeof(EmptyLayout));
        theme.GetLayout("missing", fallbackToDefault: false).ShouldBeNull();
        theme.GetLayout("missing").ShouldBe(typeof(SideMenuLayout));
        theme.GetLayoutPath("missing", fallbackToDefault: false).ShouldBeNull();
    }

    [Fact]
    public void Side_menu_layout_opens_the_phone_sidebar_drawer()
    {
        var layout = ReadThemeFile("Layouts/SideMenuLayout.razor");
        var shell = ReadThemeFile("Components/Layout/SufiAppShell.razor");
        var sidebar = ReadThemeFile("Components/Layout/SufiSidebar.razor");
        var css = ReadThemeFile("wwwroot/sufi-theme.css");

        layout.ShouldContain("SidebarOpen=\"@_mobileSidebarOpen\"");
        layout.ShouldContain("Open=\"@_mobileSidebarOpen\"");
        layout.ShouldContain("sufi-dual-sidebar-backdrop");
        shell.ShouldContain("sufi-app-shell__sidebar--open");
        sidebar.ShouldContain("sufi-sidebar--open");
        css.ShouldContain(".sufi-app-shell__sidebar--open");
        css.ShouldContain(".sufi-sidebar--open");
        css.ShouldContain("[dir=\"rtl\"] .sufi-app-shell__sidebar");
    }

    [Fact]
    public void Shell_chrome_labels_use_framework_localization_keys()
    {
        ReadThemeFile("Components/Layout/SufiSidebar.razor").ShouldContain("L[\"Expand\"]");
        ReadThemeFile("Components/Layout/SufiSidebar.razor").ShouldContain("L[\"Collapse\"]");
        ReadThemeFile("Components/Layout/SufiTopBar.razor").ShouldContain("L[\"ToggleMenu\"]");
        ReadThemeFile("Components/User/SidebarUserAvatar.razor").ShouldContain("L[\"SignIn\"]");
        ReadThemeFile("Layouts/DualSidebarLayout.razor").ShouldContain("L[\"PinSidebar\"]");
        ReadThemeFile("Layouts/DualSidebarLayout.razor").ShouldContain("L[\"CollapseSidebar\"]");
        ReadThemeFile("Components/Layout/MobileBottomMenu.razor").ShouldContain("L[\"OpenMainMenu\"]");
        ReadThemeFile("Components/Layout/MobileHeader.razor").ShouldContain("L[\"PageActions\"]");
        ReadThemeFile("Components/Public/PublicSiteHeader.razor").ShouldContain("aria-label=\"@BrandingProvider.AppName\"");
        ReadThemeFile("Components/Public/PublicAuthIsland.razor").ShouldContain("href=\"@LoginHref\"");
        ReadThemeFile("Components/Public/PublicAuthIsland.razor").ShouldContain("href=\"@ConsoleHref\"");
        ReadThemeFile("Components/Public/PublicAuthIsland.razor").ShouldNotContain("/panel/dashboard");
        ReadThemeFile("Components/Public/PublicAuthIsland.razor").ShouldNotContain("/account/login");
    }

    [Fact]
    public void Product_cultures_translate_the_new_shell_chrome_keys()
    {
        string[] keys = ["Expand", "Collapse", "ToggleMenu", "PinSidebar", "CollapseSidebar", "OpenMainMenu"];
        foreach (var culture in new[] { "en", "fa", "ar", "es" })
        {
            var texts = LoadTexts(culture + ".json");
            foreach (var key in keys)
            {
                texts[key].ShouldNotBeNullOrWhiteSpace(culture + " " + key);
            }
        }

        foreach (var key in keys)
        {
            LoadTexts("fa.json")[key].ShouldNotBe(LoadTexts("en.json")[key]);
            LoadTexts("ar.json")[key].ShouldNotBe(LoadTexts("en.json")[key]);
            LoadTexts("es.json")[key].ShouldNotBe(LoadTexts("en.json")[key]);
        }
    }

    [Fact]
    public void Layout_base_disposes_the_breadcrumb_gate()
    {
        ReadThemeFile("Layouts/SufiLayoutBase.cs").ShouldContain("_breadcrumbGate.Dispose()");
    }

    private static string ReadThemeFile(string relative)
    {
        return File.ReadAllText(ThemeCssFiles.Find("framework/SufiChain.SufiTheme.Blazor/" + relative));
    }

    private static Dictionary<string, string> LoadTexts(string fileName)
    {
        var path = ThemeCssFiles.Find(
            Path.Combine(
                "framework",
                "SufiChain.SufiPlatform.UI.Domain.Shared",
                "Localization",
                "SufiFramework",
                fileName));
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var texts = document.RootElement.GetProperty("texts");
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var property in texts.EnumerateObject())
        {
            map[property.Name] = property.Value.GetString() ?? string.Empty;
        }

        return map;
    }
}
