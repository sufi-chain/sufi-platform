using System.Text.Json;
using Shouldly;
using SufiChain.SufiPlatform.Tags.Tags;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.Tags;

public class TagsReleaseReviewTests
{
    [Fact]
    public void Overlong_color_uses_the_color_length_error_code()
    {
        var tag = new Tag(Guid.NewGuid(), "Login", "support");
        var error = Should.Throw<BusinessException>(() => tag.SetColor(new string('a', TagConsts.MaxColorLength + 1)));
        error.Code.ShouldBe(TagsErrorCodes.MaxColorLengthExceeded);
        error.Data["MaxColorLength"].ShouldBe(TagConsts.MaxColorLength);
    }

    [Fact]
    public void Product_cultures_localize_release_errors_and_permission_children()
    {
        foreach (var culture in new[] { "en", "fa", "ar", "es" })
        {
            var path = Find(
                "SufiChain.SufiPlatform.Tags.Domain.Shared/Localization/Tags/" + culture + ".json");
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            var texts = document.RootElement.GetProperty("texts");
            texts.GetProperty("Tags:TagNotFound").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Tags:MaxColorLengthExceeded").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Tags:MaxTagsPerEntityOutOfRange").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Tags:MaxTagNameLengthOutOfRange").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Permission:SufiTags.Tags.Create").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Permission:SufiTags.Tags.Update").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Permission:SufiTags.Tags.Delete").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Permission:SufiTags.TagLinks.Assign").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Permission:SufiTags.TagLinks.Unassign").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Loading").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Save").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("SettingsSavedSuccessfully").GetString().ShouldNotBeNullOrWhiteSpace();
        }
    }

    [Fact]
    public void Permission_children_settings_errors_and_fody_are_wired()
    {
        File.ReadAllText(Find("SufiChain.SufiPlatform.Tags.Domain.Shared/Permissions/TagsPermissionDefinitionProvider.cs"))
            .ShouldContain("Permission:SufiTags.Tags.Create");
        File.ReadAllText(Find("SufiChain.SufiPlatform.Tags.Domain/Tags/Tag.cs"))
            .ShouldContain("TagsErrorCodes.MaxColorLengthExceeded");
        File.ReadAllText(Find("SufiChain.SufiPlatform.Tags.Application/Settings/TagsSettingsAppService.cs"))
            .ShouldContain("TagsErrorCodes.MaxTagsPerEntityOutOfRange");
        File.ReadAllText(Find("SufiChain.SufiPlatform.Tags.Domain/FodyWeavers.xml"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
        File.ReadAllText(FindTest("SufiChain.SufiPlatform.Tags.Domain.Tests/FodyWeavers.xml"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
    }

    [Fact]
    public void Unique_indexes_match_ef_mongo_and_host_snapshot()
    {
        var ef = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.Tags.EntityFrameworkCore/EntityFrameworkCore/TagsDbContextModelCreatingExtensions.cs"));
        ef.ShouldContain("b.HasIndex(x => new { x.TenantId, x.EntityType, x.EntityId, x.TagId })");
        ef.ShouldContain(".IsUniqueIncludingNulls(builder);");

        var mongo = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.Tags.MongoDB/MongoDB/TagsMongoDbContextExtensions.cs"));
        mongo.ShouldContain("IX_TagLink_TenantId_EntityType_EntityId_TagId");
        mongo.ShouldContain("Unique = true");

        var snapshot = File.ReadAllText(FindHost("Migrations/Tags/TagsDbContextModelSnapshot.cs"));
        snapshot.ShouldContain("\"TenantId\", \"EntityType\", \"EntityId\", \"TagId\"");
        snapshot.ShouldContain(".IsUnique()");
        snapshot.ShouldNotContain("HasFilter(\"[TenantId] IS NOT NULL\"");
    }

    private static string Find(string relativePath)
    {
        var root = FindRepoRoot();
        var path = Path.Combine(root, "modules", "tags", "src", relativePath.Replace('/', Path.DirectorySeparatorChar));
        File.Exists(path).ShouldBeTrue(path);
        return path;
    }

    private static string FindTest(string relativePath)
    {
        var root = FindRepoRoot();
        var path = Path.Combine(root, "test", "tags", relativePath.Replace('/', Path.DirectorySeparatorChar));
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
