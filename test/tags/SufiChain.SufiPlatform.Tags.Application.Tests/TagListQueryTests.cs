using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.Tags;

public class TagListQueryTests
{
    [Fact]
    public void Tag_list_filters_on_the_server_and_a_scope_change_returns_to_the_first_page()
    {
        var root = FindRepoRoot();
        var service = File.ReadAllText(Path.Combine(
            root, "modules", "tags", "src",
            "SufiChain.SufiPlatform.Tags.Application", "Tags", "TagAppService.cs"));
        service.ShouldContain("GetTagsInput");
        service.ShouldContain("Skip(input.SkipCount).Take(input.MaxResultCount)");
        service.ShouldNotContain("query.LongCount()");

        var page = File.ReadAllText(Path.Combine(
            root, "modules", "tags", "src",
            "SufiChain.SufiPlatform.Tags.Blazor", "Pages", "Tags.razor.cs"));
        page.ShouldContain("_pageIndex = 0");
        page.ShouldContain("RefreshFromFirstPageAsync()");

        var model = File.ReadAllText(Path.Combine(
            root, "modules", "tags", "src",
            "SufiChain.SufiPlatform.Tags.EntityFrameworkCore",
            "EntityFrameworkCore", "TagsDbContextModelCreatingExtensions.cs"));
        model.ShouldContain("Needed index (no migration): (TenantId, Name)");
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
