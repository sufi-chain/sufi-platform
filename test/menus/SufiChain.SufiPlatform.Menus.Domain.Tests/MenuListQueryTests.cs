using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.Menus;

public class MenuListQueryTests
{
    [Fact]
    public void Menu_list_queries_one_page_and_a_search_returns_to_the_first_page()
    {
        var root = FindRepoRoot();
        var service = File.ReadAllText(Path.Combine(
            root, "modules", "menus", "src",
            "SufiChain.SufiPlatform.Menus.Application", "Menus", "MenuAppService.cs"));
        service.ShouldContain("GetQueryableAsync()");
        service.ShouldContain("Skip(input.SkipCount).Take(input.MaxResultCount)");
        service.ShouldNotContain("GetListAsync(includeDetails: false)");

        var page = File.ReadAllText(Path.Combine(
            root, "modules", "menus", "src",
            "SufiChain.SufiPlatform.Menus.Blazor", "Pages", "Menus.razor.cs"));
        page.ShouldContain("_pageIndex = 0");
        page.ShouldContain("RefreshFromFirstPageAsync()");

        var model = File.ReadAllText(Path.Combine(
            root, "modules", "menus", "src",
            "SufiChain.SufiPlatform.Menus.EntityFrameworkCore",
            "EntityFrameworkCore", "MenusDbContextModelCreatingExtensions.cs"));
        model.ShouldContain("HasIndex(x => new { x.TenantId, x.IsActive, x.DisplayName })");
    }

    [Fact]
    public void Menu_list_rerenders_after_hiding_the_initial_skeleton()
    {
        var page = File.ReadAllText(Path.Combine(
            FindRepoRoot(), "modules", "menus", "src",
            "SufiChain.SufiPlatform.Menus.Blazor", "Pages", "Menus.razor.cs"));
        var afterHide = page[page.IndexOf("_showInitialSkeleton = false;", StringComparison.Ordinal)..];

        afterHide.ShouldStartWith("_showInitialSkeleton = false;");
        afterHide[..afterHide.IndexOf('}')].ShouldContain("await InvokeAsync(StateHasChanged);");
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "SufiChain.SufiPlatform.slnx")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("SufiChain.SufiPlatform.slnx");
    }
}
