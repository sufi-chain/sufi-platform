using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.ShortLinks;

public class ShortLinkListQueryTests
{
    [Fact]
    public void The_list_resolves_the_public_origin_once()
    {
        var root = FindRepoRoot();
        var service = File.ReadAllText(Path.Combine(
            root, "modules", "short-links", "src",
            "SufiChain.SufiPlatform.ShortLinks.Application", "ShortUrlAppService.cs"));
        var listStart = service.IndexOf("GetListAsync(GetShortUrlListDto input)", StringComparison.Ordinal);
        var list = service[listStart..service.IndexOf("UpdateAsync", listStart, StringComparison.Ordinal)];
        list.Split("GetOriginAsync()").Length.ShouldBe(2);
        list.ShouldContain("ShortLinkPublicUrl.Build(origin, item.ShortCode)");

        var model = File.ReadAllText(Path.Combine(
            root, "modules", "short-links", "src",
            "SufiChain.SufiPlatform.ShortLinks.EntityFrameworkCore",
            "EntityFrameworkCore", "ShortLinksDbContextModelCreatingExtensions.cs"));
        model.ShouldContain("b.HasIndex(x => new { x.TenantId, x.ShortCode }).IsUnique();");
        model.ShouldContain("b.HasIndex(x => new { x.TenantId, x.CreationTime });");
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
