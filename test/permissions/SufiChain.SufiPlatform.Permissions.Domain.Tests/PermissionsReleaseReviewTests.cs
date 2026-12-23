using System.Text.Json;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.Permissions;

public class PermissionsReleaseReviewTests
{
    [Fact]
    public void Permissions_solution_lists_the_current_project_names()
    {
        var slnx = File.ReadAllText(Find("SufiChain.SufiPlatform.Permissions.slnx", "modules/permissions"));
        slnx.ShouldContain("SufiChain.SufiPlatform.Permissions.Domain.csproj");
        slnx.ShouldContain("SufiChain.SufiPlatform.Permissions.HttpApi.csproj");
        slnx.ShouldNotContain("SufiChain.SufiAbp.PermissionManagement");
    }

    [Fact]
    public void Resource_lookup_and_grant_reads_check_provider_policy_and_localize_display_names()
    {
        var app = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.Permissions.Application/PermissionAppService.cs"));
        app.ShouldContain("GetResourceProviderKeyLookupServicesAsync");
        app.ShouldContain("SearchResourceProviderKeyAsync");
        CountOccurrences(app, "await CheckAnyProviderPolicyAsync();").ShouldBeGreaterThanOrEqualTo(4);
        app.ShouldContain("service.DisplayName.Localize(StringLocalizerFactory)");
        app.ShouldContain("GetResourcePermissionDisplayNameAsync");
        app.ShouldNotContain("DisplayName = permission\r\n");
        app.ShouldNotContain("DisplayName = permission\n");
        app.ShouldNotContain("DisplayName = grant.Name");

        var controller = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.Permissions.HttpApi/Controllers/PermissionsController.cs"));
        controller.ShouldNotContain("//public class PermissionsController");
        controller.ShouldContain("GetResourceDefinitionsAsync");
    }

    [Fact]
    public void Product_cultures_localize_the_permissions_error_codes()
    {
        foreach (var culture in new[] { "en", "fa", "ar", "es" })
        {
            var path = Find(
                "SufiChain.SufiPlatform.Permissions.Domain.Shared/Localization/Permissions/" + culture + ".json");
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            var texts = document.RootElement.GetProperty("texts");
            texts.GetProperty("Permissions:PermissionDisabled").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Permissions:ProviderIncompatible").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Permissions:MultiTenancySideIncompatible").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Permissions:UnknownProvider").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Permissions:InvalidPermissionName").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Permissions:UnknownProviderKeyLookupService").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Permissions:ProviderKeyLookupServiceUnavailable").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Permissions:ResourcePermissionProviderUnavailable").GetString().ShouldNotBeNullOrWhiteSpace();
        }
    }

    [Fact]
    public void Unique_indexes_include_host_rows_and_regular_permission_names()
    {
        var ef = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.Permissions.EntityFrameworkCore/EntityFrameworkCore/SufiPermissionsDbContextModelCreatingExtensions.cs"));
        ef.ShouldContain("HasIndex(x => new { x.TenantId, x.Name, x.ProviderName, x.ProviderKey }).IsUnique()");
        ef.ShouldContain("HasIndex(x => new { x.TenantId, x.Name, x.ResourceName, x.ResourceKey, x.ProviderName, x.ProviderKey }).IsUnique()");
        ef.ShouldContain("HasIndex(x => new { x.ResourceName, x.Name }).IsUnique()");
        ef.ShouldNotContain("HasFilter");

        var mongo = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.Permissions.MongoDB/SufiPermissionsMongoDbContextExtensions.cs"));
        mongo.ShouldContain("Unique = true");
        mongo.ShouldContain("IX_PermissionGrant_Tenant_Name_Provider");
        mongo.ShouldContain("IX_ResourcePermissionGrant_Tenant_Resource_Provider");

        var initial = File.ReadAllText(FindHost("Migrations/Core/20261222140634_InitialCore.cs"));
        AssertUnfilteredUniqueIndex(initial, "IX_SufiPermissions.PermissionGrants_TenantId_Name_ProviderName_ProviderKey");
        AssertUnfilteredUniqueIndex(initial, "IX_SufiPermissions.ResourcePermissionGrants_TenantId_Name_ResourceName_ResourceKey_ProviderName_ProviderKey");
        AssertUnfilteredUniqueIndex(initial, "IX_SufiPermissions.Permissions_ResourceName_Name");

        var snapshot = File.ReadAllText(FindHost("Migrations/Core/SufiPlatformDbContextModelSnapshot.cs"));
        AssertSnapshotIndexHasNoFilter(snapshot, "HasIndex(\"TenantId\", \"Name\", \"ProviderName\", \"ProviderKey\")");
        AssertSnapshotIndexHasNoFilter(snapshot, "HasIndex(\"TenantId\", \"Name\", \"ResourceName\", \"ResourceKey\", \"ProviderName\", \"ProviderKey\")");
        AssertSnapshotIndexHasNoFilter(snapshot, "HasIndex(\"ResourceName\", \"Name\")");
    }

    [Fact]
    public void Fody_weavers_disable_captured_context()
    {
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Permissions.Domain/FodyWeavers.xml"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Permissions.Application/FodyWeavers.xml"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Permissions.Domain.Tests/FodyWeavers.xml",
                "test/permissions"))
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

    private static void AssertSnapshotIndexHasNoFilter(string snapshot, string indexCall)
    {
        var start = snapshot.IndexOf(indexCall, StringComparison.Ordinal);
        start.ShouldBeGreaterThanOrEqualTo(0);
        var block = snapshot.Substring(start, Math.Min(180, snapshot.Length - start));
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

    private static string Find(string relative, string root = "modules/permissions/src")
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
