using System.Text.Json;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.ShortLinks;

public class ShortLinksReleaseReviewTests
{
    [Fact]
    public void Short_links_solution_lists_the_current_project_names()
    {
        var slnx = File.ReadAllText(Find("SufiChain.SufiPlatform.ShortLinks.slnx", "modules/short-links"));
        slnx.ShouldContain("SufiChain.SufiPlatform.ShortLinks.Domain.csproj");
        slnx.ShouldContain("SufiChain.SufiPlatform.ShortLinks.Blazor.csproj");
        slnx.ShouldContain("test/short-links/SufiChain.SufiPlatform.ShortLinks.Domain.Tests");
        slnx.ShouldNotContain("SufiChain.SufiAbp.ShortLinkGenerator");
    }

    [Fact]
    public void Product_cultures_keep_one_menu_key_and_localize_release_errors()
    {
        foreach (var culture in new[] { "en", "fa", "ar", "es" })
        {
            var path = Find(
                "SufiChain.SufiPlatform.ShortLinks.Domain.Shared/Localization/ShortLinks/" + culture + ".json");
            var json = File.ReadAllText(path);
            CountOccurrences(json, "\"Menu:SufiShortLinks\"").ShouldBe(1);
            CountOccurrences(json, "\"Permission:SufiShortLinks\"").ShouldBe(1);
            using var document = JsonDocument.Parse(json);
            var texts = document.RootElement.GetProperty("texts");
            texts.GetProperty("ShortLinks:FeatureDisabled").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("ShortLinks:IdOrShortCodeRequired").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Search").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Loading").GetString().ShouldNotBeNullOrWhiteSpace();
        }
    }

    [Fact]
    public void Generate_create_permission_feature_errors_and_custom_repositories_are_wired()
    {
        File.ReadAllText(Find("SufiChain.SufiPlatform.ShortLinks.Application/ShortUrlAppService.cs"))
            .ShouldContain("[Authorize(ShortLinksPermissions.ShortLinks.Create)]");
        File.ReadAllText(Find("SufiChain.SufiPlatform.ShortLinks.Domain/ShortUrlManager.cs"))
            .ShouldContain("ShortLinksErrorCodes.FeatureDisabled");
        File.ReadAllText(Find("SufiChain.SufiPlatform.ShortLinks.Application/Mcp/ShortLinksAnalyticsMcpAppService.cs"))
            .ShouldContain("ShortLinksErrorCodes.IdOrShortCodeRequired");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.ShortLinks.EntityFrameworkCore/EntityFrameworkCore/SufiShortLinksEntityFrameworkCoreModule.cs"))
            .ShouldContain("AddRepository<ShortUrl, EfCoreShortUrlRepository>()");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.ShortLinks.MongoDB/MongoDB/SufiShortLinksMongoDbModule.cs"))
            .ShouldContain("AddRepository<ShortUrl, MongoShortUrlRepository>()");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.ShortLinks.MongoDB/MongoDB/ShortLinksMongoDbContext.cs"))
            .ShouldContain("modelBuilder.ConfigureSufiShortLinks()");
    }

    [Fact]
    public void Unique_index_keeps_short_codes_unique_per_tenant()
    {
        var ef = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.ShortLinks.EntityFrameworkCore/EntityFrameworkCore/ShortLinksDbContextModelCreatingExtensions.cs"));
        ef.ShouldContain("b.HasIndex(x => new { x.TenantId, x.ShortCode }).IsUnique();");

        var mongo = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.ShortLinks.MongoDB/MongoDB/SufiShortLinksMongoDbContextExtensions.cs"));
        mongo.ShouldContain("IX_ShortUrl_TenantId_ShortCode");
        mongo.ShouldContain("Unique = true");

        var initial = File.ReadAllText(FindHost("Migrations/ShortLinks/20261221222303_InitialShortLinks.cs"));
        initial.ShouldContain("IX_SufiShortLinks.ShortUrls_TenantId_ShortCode");
        initial.ShouldContain("unique: true");
    }

    private static int CountOccurrences(string text, string value)
    {
        var count = 0;
        var index = 0;
        while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }

        return count;
    }

    private static string Find(string relativePath, string? under = null)
    {
        var root = FindRepoRoot();
        var path = under is null
            ? Path.Combine(root, "modules", "short-links", "src", relativePath.Replace('/', Path.DirectorySeparatorChar))
            : Path.Combine(root, under.Replace('/', Path.DirectorySeparatorChar), relativePath);

        File.Exists(path).ShouldBeTrue(path);
        return path;
    }

    private static string FindHost(string relativePath)
    {
        var dir = new DirectoryInfo(FindRepoRoot());
        while (dir is not null)
        {
            var candidate = Path.Combine(
                dir.FullName,
                "hosts",
                "SufiChane.SufiPlatform",
                "src",
                "SufiChane.SufiPlatform.EntityFrameworkCore",
                relativePath.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relativePath);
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
