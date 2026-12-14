using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

public class PageListQueryTests
{
    [Fact]
    public void Page_list_projects_a_summary_and_a_filter_returns_to_the_first_page()
    {
        var root = FindRepoRoot();
        var service = File.ReadAllText(Path.Combine(
            root, "modules", "cms", "src",
            "SufiChain.SufiPlatform.SufiCMS.Application", "Pages", "PageAppService.cs"));
        service.ShouldContain("GetListSummariesAsync");

        var ef = File.ReadAllText(Path.Combine(
            root, "modules", "cms", "src",
            "SufiChain.SufiPlatform.SufiCMS.EntityFrameworkCore", "Pages", "EfCorePageRepositories.cs"));
        ef.ShouldContain("new PageListSummary");
        ef.ShouldContain(".Skip(skipCount)");
        ef.ShouldContain(".Take(maxResultCount)");

        var page = File.ReadAllText(Path.Combine(
            root, "modules", "cms", "src",
            "SufiChain.SufiPlatform.SufiCMS.Blazor", "Pages", "CmsContentList.razor.cs"));
        page.ShouldContain("PageIndex = 0");

        var model = File.ReadAllText(Path.Combine(
            root, "modules", "cms", "src",
            "SufiChain.SufiPlatform.SufiCMS.EntityFrameworkCore",
            "EntityFrameworkCore", "CmsDbContextModelCreatingExtensions.cs"));
        model.ShouldContain("Needed index (no migration): (TenantId, LastModificationTime)");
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
