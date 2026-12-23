using System.Text.Json;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.Localization;

public class LocalizationReleaseReviewTests
{
    [Fact]
    public void Localization_solution_lists_the_current_project_names()
    {
        var slnx = File.ReadAllText(Find("SufiChain.SufiPlatform.Localization.slnx", "modules/localization"));
        slnx.ShouldContain("SufiChain.SufiPlatform.Localization.Application.csproj");
        slnx.ShouldContain("SufiChain.SufiPlatform.Localization.Blazor.Public.csproj");
        slnx.ShouldContain("SufiChain.SufiPlatform.Localization.MongoDB.csproj");
        slnx.ShouldNotContain("SufiChain.SufiAbp.LocalizationManagement");
    }

    [Fact]
    public void Resource_permissions_set_enabled_and_duplicate_error_are_protected()
    {
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Localization.Application.Contracts/Permissions/LocalizationPermissionDefinitionProvider.cs"))
            .ShouldContain("Permission:LocalizationResources.Create");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Localization.Application.Contracts/Permissions/LocalizationPermissionDefinitionProvider.cs"))
            .ShouldContain("Permission:LocalizationResources.Update");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Localization.Application.Contracts/Permissions/LocalizationPermissionDefinitionProvider.cs"))
            .ShouldContain("Permission:LocalizationResources.Delete");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Localization.Application/LocalizationResourceAppService.cs"))
            .ShouldContain("[Authorize(LocalizationPermissions.Resources.Update)]");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Localization.Application/LocalizationTextAppService.cs"))
            .ShouldContain("\"en\", \"fa\", \"ar\", \"es\"");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Localization.Blazor/Pages/LocalizationTexts.razor"))
            .ShouldContain("AriaLabel=\"@L[\"SearchKeyOrValue\"]\"");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Localization.MongoDB/SufiLocalizationMongoDbModule.cs"))
            .ShouldContain("MongoLocalizationTextRepository");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Localization.MongoDB/Repositories/MongoLocalizationTextRepository.cs"))
            .ShouldContain("await DeleteAsync(t => t.ResourceName == resourceName, cancellationToken: cancellationToken);");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Localization.EntityFrameworkCore/EntityFrameworkCore/LocalizationDbContextModelCreatingExtensions.cs"))
            .ShouldContain("b.HasIndex(x => new { x.TenantId, x.ResourceName, x.CultureName, x.Key }).IsUnique();");
    }

    [Fact]
    public void Host_initial_text_uniqueness_includes_host_rows()
    {
        var initial = File.ReadAllText(FindHost(
            "Migrations/Localization/20261222140818_InitialLocalization.cs"));
        initial.ShouldContain("IX_SufiLocalization.Texts_TenantId_ResourceName_CultureName_Key");
        initial.ShouldContain("unique: true);");
        var textsIndex = initial.IndexOf("IX_SufiLocalization.Texts_TenantId_ResourceName_CultureName_Key", StringComparison.Ordinal);
        textsIndex.ShouldBeGreaterThan(-1);
        initial[textsIndex..].ShouldNotContain("filter:");

        var snapshot = File.ReadAllText(FindHost(
            "Migrations/Localization/LocalizationDbContextModelSnapshot.cs"));
        var snapshotIndex = snapshot.IndexOf("b.HasIndex(\"TenantId\", \"ResourceName\", \"CultureName\", \"Key\")", StringComparison.Ordinal);
        snapshotIndex.ShouldBeGreaterThan(-1);
        snapshot[snapshotIndex..(snapshotIndex + 120)].ShouldContain(".IsUnique();");
        snapshot[snapshotIndex..(snapshotIndex + 120)].ShouldNotContain("HasFilter");
    }

    [Fact]
    public void Missing_locale_keys_are_present_in_every_culture()
    {
        foreach (var culture in new[] { "en", "fa", "ar", "es" })
        {
            var path = Find(
                "SufiChain.SufiPlatform.Localization.Domain.Shared/Localization/Localization/" + culture + ".json");
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            var texts = document.RootElement.GetProperty("texts");
            texts.GetProperty("Permission:LocalizationResources.Create").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Permission:LocalizationResources.Update").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Permission:LocalizationResources.Delete").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("SufiChain.SufiPlatform.Localization:010001").GetString().ShouldNotBeNullOrWhiteSpace();
        }
    }

    [Fact]
    public void Fody_weavers_disable_captured_context()
    {
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Localization.Application/FodyWeavers.xml"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Localization.Domain.Tests/FodyWeavers.xml",
                "test/localization"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
    }

    private static string Find(string relative, string root = "modules/localization/src")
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
