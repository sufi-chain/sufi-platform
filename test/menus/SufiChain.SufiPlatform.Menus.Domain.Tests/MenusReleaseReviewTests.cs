using System.Text.Json;
using Shouldly;
using SufiChain.SufiPlatform.Menus.Menus;
using Xunit;

namespace SufiChain.SufiPlatform.Menus;

public class MenusReleaseReviewTests
{
    [Fact]
    public void Menus_solution_lists_the_current_project_names()
    {
        var slnx = File.ReadAllText(Find("SufiChain.SufiPlatform.Menus.slnx", "modules/menus"));
        slnx.ShouldContain("SufiChain.SufiPlatform.Menus.Application.csproj");
        slnx.ShouldContain("SufiChain.SufiPlatform.Menus.MongoDB.csproj");
        slnx.ShouldNotContain("SufiChain.SufiAbp.MenuManagement");
    }

    [Fact]
    public void Description_order_slug_and_search_defects_are_protected()
    {
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Menus.Domain/Menus/Menu.cs"))
            .ShouldContain("MenusErrorCodes.DescriptionTooLong");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Menus.Domain/Menus/Menu.cs"))
            .ShouldNotContain("MenusErrorCodes.MenuItemInvalidTarget");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Menus.Domain/Menus/MenuItem.cs"))
            .ShouldContain("MenusErrorCodes.DisplayOrderInvalid");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Menus.Application/Menus/PublicMenuAppService.cs"))
            .ShouldContain("if (item == null || !IncludeInSharedPublicCache(item))");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Menus.Application/Menus/MenuItemAppService.cs"))
            .ShouldContain("LocalizeItemsAsync([cached.Item]");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Menus.Blazor/Pages/Menus.razor"))
            .ShouldContain("AriaLabel=\"@L[\"SearchMenus\"]\"");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Menus.Blazor/Components/MenuItemMoveModal.razor.cs"))
            .ShouldContain("MenuItemUrlRules.TryParseDisplayOrder");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Menus.HttpApi.Client/SufiMenusHttpApiClientModule.cs"))
            .ShouldContain("AddHttpClientProxies");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Menus.EntityFrameworkCore/EntityFrameworkCore/MenusDbContextModelCreatingExtensions.cs"))
            .ShouldContain(".HasFilter(\"[IsDeleted] = 0\")");
    }

    [Fact]
    public void Host_initial_unique_indexes_filter_soft_deleted_rows()
    {
        var initial = File.ReadAllText(FindHost(
            "Migrations/Menus/20261222141047_InitialMenus.cs"));
        initial.ShouldContain("unique: true,");
        initial.ShouldContain("filter: \"[IsDeleted] = 0\");");

        var snapshot = File.ReadAllText(FindHost(
            "Migrations/Menus/MenusDbContextModelSnapshot.cs"));
        snapshot.ShouldContain(".HasFilter(\"[IsDeleted] = 0\");");
    }

    [Fact]
    public void Missing_locale_keys_are_present_in_every_culture()
    {
        foreach (var culture in new[] { "en", "fa", "ar", "es" })
        {
            var path = Find(
                "SufiChain.SufiPlatform.Menus.Domain.Shared/Localization/Menus/" + culture + ".json");
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            var texts = document.RootElement.GetProperty("texts");
            texts.GetProperty("InvalidEntityId").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Sufi.Menus:MenuAlreadyExists").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Sufi.Menus:MenuNotFound").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Sufi.Menus:MenuItemNotFound").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Sufi.Menus:MenuItemSlugAlreadyExists").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Sufi.Menus:MenuItemCircularReference").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Sufi.Menus:MenuItemInvalidParent").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Sufi.Menus:MenuItemInvalidTarget").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Sufi.Menus:CannotMoveMenuItemAcrossMenus").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Sufi.Menus:DescriptionTooLong").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Sufi.Menus:DisplayOrderInvalid").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Menus:MenuItemInvalidTarget").GetString().ShouldNotBeNullOrWhiteSpace();
        }
    }

    [Fact]
    public void Public_slug_cache_skips_a_missing_item()
    {
        PublicMenuAppService.IncludeInSharedPublicCache(null).ShouldBeFalse();
    }

    [Fact]
    public void Fody_weavers_disable_captured_context()
    {
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Menus.Application/FodyWeavers.xml"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Menus.Domain.Tests/FodyWeavers.xml",
                "test/menus"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
    }

    private static string Find(string relative, string root = "modules/menus/src")
    {
        var path = FindOptional(relative, root);
        if (path != null)
        {
            return path;
        }

        throw new DirectoryNotFoundException(relative);
    }

    private static string FindHost(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(
                dir.FullName,
                "hosts",
                "SufiChane.SufiPlatform",
                "src",
                "SufiChane.SufiPlatform.EntityFrameworkCore",
                relative.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relative);
    }

    private static string? FindOptional(string relative, string root)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, root, relative.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        return null;
    }
}
