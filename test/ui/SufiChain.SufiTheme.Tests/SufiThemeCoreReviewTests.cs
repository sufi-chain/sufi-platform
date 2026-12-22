using System.Text.Json;
using Microsoft.Extensions.Options;
using Shouldly;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.UI.Navigation;
using SufiChain.SufiTheme;
using Xunit;

namespace SufiChain.SufiTheme.Tests;

public class SufiThemeCoreReviewTests
{
    [Fact]
    public void Mobile_composer_keeps_shortcuts_then_selected_menu_urls_without_duplicates()
    {
        var shortcuts = new[]
        {
            new MobileMenuShortcut("home", "MobileShortcut:Home", "/panel", "house", order: 1),
            new MobileMenuShortcut("chat", "MobileShortcut:ChatInbox", "/panel/chat/", "chat", order: 0)
        };
        var menu = new[]
        {
            new ApplicationMenuItem("Home", "Home", "/panel"),
            new ApplicationMenuItem("Admin", "Admin")
            {
                Items =
                {
                    new ApplicationMenuItem("Users", "Users", "panel/users")
                }
            }
        };

        var links = MobileBottomMenuComposer.Compose(shortcuts, menu, selector: null);

        links.Select(link => link.Name).ShouldBe(["chat", "home", "Admin"]);
        links[2].Url.ShouldBe("panel/users");
        links[0].LocalizeLabel.ShouldBeTrue();
        links[2].LocalizeLabel.ShouldBeFalse();
    }

    [Fact]
    public void Shortcut_selection_matches_normalized_paths_and_ignores_query()
    {
        MobileShortcutSelection.Normalize("panel/users/?tab=1").ShouldBe("/panel/users");
        MobileShortcutSelection.IsCurrent("/panel/users", "panel/users/?tab=1").ShouldBeTrue();
        MobileShortcutSelection.IsCurrent("/panel", "/panel/users").ShouldBeFalse();
        MobileShortcutSelection.IsCurrent("", "/panel").ShouldBeFalse();
    }

    [Fact]
    public void Sufi1Theme_returns_null_for_unknown_layouts_when_fallback_is_disabled()
    {
        RegisterLayouts();
        var theme = new Sufi1Theme(Options.Create(new SufiThemeBlazorOptions
        {
            Layout = typeof(ApplicationLayout)
        }));

        theme.GetLayout(StandardLayouts.Application).ShouldBe(typeof(ApplicationLayout));
        theme.GetLayout(StandardLayouts.Account).ShouldBe(typeof(AccountLayout));
        theme.GetLayout(StandardLayouts.Empty).ShouldBe(typeof(EmptyLayout));
        theme.GetLayout("missing", fallbackToDefault: false).ShouldBeNull();
        theme.GetLayout("missing").ShouldBe(typeof(ApplicationLayout));
        theme.GetLayoutPath("missing", fallbackToDefault: false).ShouldBeNull();
    }

    [Fact]
    public void Product_cultures_translate_the_dim_theme_style()
    {
        foreach (var culture in new[] { "en", "fa", "ar", "es" })
        {
            var texts = LoadTexts(culture + ".json");
            texts["Theme:Dim"].ShouldNotBeNullOrWhiteSpace(culture);
        }

        LoadTexts("fa.json")["Theme:Dim"].ShouldNotBe(LoadTexts("en.json")["Theme:Dim"]);
        LoadTexts("ar.json")["Theme:Dim"].ShouldNotBe(LoadTexts("en.json")["Theme:Dim"]);
        LoadTexts("es.json")["Theme:Dim"].ShouldNotBe(LoadTexts("en.json")["Theme:Dim"]);
    }

    private static void RegisterLayouts()
    {
        SufiLayouts.SideMenu = typeof(ApplicationLayout);
        SufiLayouts.TopMenu = typeof(PublicLayout);
        SufiLayouts.DualSidebar = typeof(DualSidebarLayout);
        SufiLayouts.Account = typeof(AccountLayout);
        SufiLayouts.Empty = typeof(EmptyLayout);
        SufiLayouts.Null = typeof(NullLayout);
        SufiLayouts.Mobile = typeof(MobileLayout);
        SufiLayouts.IsRegistered.ShouldBeTrue();
    }

    private static Dictionary<string, string> LoadTexts(string fileName)
    {
        var path = FindFile(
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

    private static string FindFile(string relativePath)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            candidate = Path.Combine(dir.FullName, "sufi-platform", relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relativePath);
    }

    private sealed class ApplicationLayout;
    private sealed class PublicLayout;
    private sealed class DualSidebarLayout;
    private sealed class AccountLayout;
    private sealed class EmptyLayout;
    private sealed class NullLayout;
    private sealed class MobileLayout;
}
