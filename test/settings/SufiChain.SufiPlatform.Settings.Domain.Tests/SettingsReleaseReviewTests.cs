using System.Text.Json;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.Settings;

public class SettingsReleaseReviewTests
{
    [Fact]
    public void Settings_solution_lists_the_current_project_names()
    {
        var slnx = File.ReadAllText(Find("SufiChain.SufiPlatform.Settings.slnx", "modules/settings"));
        slnx.ShouldContain("SufiChain.SufiPlatform.Settings.Domain.csproj");
        slnx.ShouldContain("SufiChain.SufiPlatform.Settings.Blazor.csproj");
        slnx.ShouldNotContain("SufiChain.SufiAbp.SettingManagement");
    }

    [Fact]
    public void Product_cultures_localize_settings_errors_and_keep_one_menu_key()
    {
        foreach (var culture in new[] { "en", "fa", "ar", "es" })
        {
            var path = Find(
                "SufiChain.SufiPlatform.Settings.Domain.Shared/Localization/Settings/" + culture + ".json");
            var json = File.ReadAllText(path);
            CountOccurrences(json, "\"Menu:Settings\"").ShouldBe(1);
            using var document = JsonDocument.Parse(json);
            var texts = document.RootElement.GetProperty("texts");
            texts.GetProperty("Settings:FeatureDisabled").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Language:NotConfigured").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("SettingValue:OutOfRange").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("SmtpNotConfigured").GetString().ShouldNotBeNullOrWhiteSpace();
        }
    }

    [Fact]
    public void Feature_language_and_timezone_errors_are_localized()
    {
        File.ReadAllText(Find("SufiChain.SufiPlatform.Settings.Application/IdentitySettingsAppService.cs"))
            .ShouldContain("Settings:FeatureDisabled");
        File.ReadAllText(Find("SufiChain.SufiPlatform.Settings.Application/ExternalAuthSettingsAppService.cs"))
            .ShouldContain("Settings:FeatureDisabled");
        File.ReadAllText(Find("SufiChain.SufiPlatform.Settings.Application/TimeZoneSettingsAppService.cs"))
            .ShouldContain("Settings:FeatureDisabled");
        File.ReadAllText(Find("SufiChain.SufiPlatform.Settings.Application/CurrentUserLanguagePreferenceAppService.cs"))
            .ShouldContain("Language:NotConfigured");
        File.ReadAllText(Find("SufiChain.SufiPlatform.Settings.Application/EmailSettingsAppService.cs"))
            .ShouldContain("UserFriendlyException(L[\"SmtpNotConfigured\"])");
        File.ReadAllText(Find("SufiChain.SufiPlatform.Settings.Application/IdentitySettingsAppService.cs"))
            .ShouldContain("SettingValue:OutOfRange");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Settings.Application.Contracts/IExternalAuthSettingsAppService.cs"))
            .ShouldContain("IApplicationService");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Settings.Application.Contracts/EmailSettingsHostLock.cs"))
            .ShouldContain("?section=email");
        File.ReadAllText(Find("SufiChain.SufiPlatform.Settings.Domain/Entities/Setting.cs"))
            .ShouldNotContain("Value = {Value}");
    }

    [Fact]
    public void Unique_index_includes_global_settings_with_null_provider_keys()
    {
        var ef = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.Settings.EntityFrameworkCore/EntityFrameworkCore/SufiSettingsDbContextModelCreatingExtensions.cs"));
        ef.ShouldContain("HasIndex(x => new { x.Name, x.ProviderName, x.ProviderKey }).IsUnique(true)");
        ef.ShouldNotContain("HasFilter");

        var mongo = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.Settings.MongoDB/SettingsMongoDbContextExtensions.cs"));
        mongo.ShouldContain("IX_Setting_Name_Provider");
        mongo.ShouldContain("Unique = true");

        var initial = File.ReadAllText(FindHost("Migrations/Core/20261222140634_InitialCore.cs"));
        AssertUnfilteredUniqueIndex(initial, "IX_SufiSettings.Settings_Name_ProviderName_ProviderKey");

        var snapshot = File.ReadAllText(FindHost("Migrations/Core/SufiPlatformDbContextModelSnapshot.cs"));
        AssertSnapshotSettingsIndexHasNoFilter(snapshot);
    }

    [Fact]
    public void Fody_weavers_disable_captured_context()
    {
        File.ReadAllText(Find("SufiChain.SufiPlatform.Settings.Domain/FodyWeavers.xml"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
        File.ReadAllText(Find("SufiChain.SufiPlatform.Settings.Application/FodyWeavers.xml"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
        File.ReadAllText(Find("SufiChain.SufiPlatform.Settings.Blazor/FodyWeavers.xml"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Settings.Domain.Tests/FodyWeavers.xml",
                "test/settings"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
    }

    private static void AssertUnfilteredUniqueIndex(string initial, string indexName)
    {
        var start = initial.IndexOf(indexName, StringComparison.Ordinal);
        start.ShouldBeGreaterThanOrEqualTo(0);
        var end = initial.IndexOf("migrationBuilder.CreateIndex(", start + indexName.Length, StringComparison.Ordinal);
        if (end < 0)
        {
            end = initial.Length;
        }

        var block = initial.Substring(start, end - start);
        block.ShouldContain("unique: true");
        block.ShouldNotContain("filter:");
    }

    private static void AssertSnapshotSettingsIndexHasNoFilter(string snapshot)
    {
        var table = snapshot.IndexOf("b.ToTable(\"SufiSettings.Settings\"", StringComparison.Ordinal);
        table.ShouldBeGreaterThan(0);
        var start = snapshot.LastIndexOf("HasIndex(\"Name\", \"ProviderName\", \"ProviderKey\")", table, StringComparison.Ordinal);
        start.ShouldBeGreaterThanOrEqualTo(0);
        var block = snapshot.Substring(start, table - start);
        block.ShouldContain(".IsUnique()");
        block.ShouldNotContain(".HasFilter(");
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

    private static string Find(string relative, string root = "modules/settings/src")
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
