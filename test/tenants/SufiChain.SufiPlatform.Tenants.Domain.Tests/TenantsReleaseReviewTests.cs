using System.Text.Json;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.Tenants;

public class TenantsReleaseReviewTests
{
    [Fact]
    public void Invalid_database_name_uses_the_localized_error_code()
    {
        var tenant = new Tenant(Guid.NewGuid(), "Demo", "DEMO");
        var error = Should.Throw<Volo.Abp.BusinessException>(() => tenant.SetDatabaseName("demo-db"));
        error.Code.ShouldBe(TenantsErrorCodes.InvalidDatabaseName);
        error.Data["DatabaseName"].ShouldBe("demo-db");
    }

    [Fact]
    public void Product_cultures_localize_release_errors_and_keep_one_menu_key()
    {
        foreach (var culture in new[] { "en", "fa", "ar", "es" })
        {
            var path = Find(
                "SufiChain.SufiPlatform.Tenants.Domain.Shared/Localization/Tenants/" + culture + ".json");
            var json = File.ReadAllText(path);
            json.Split("\"Menu:Tenants\"").Length.ShouldBe(2);
            using var document = JsonDocument.Parse(json);
            var texts = document.RootElement.GetProperty("texts");
            texts.GetProperty("TenantManagement:InvalidDatabaseName").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("TenantManagement:InvalidDomainHost").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("TenantManagement:InvalidSubdomain").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("TenantManagement:TenantNameRequired").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("TenantManagement:TenantNormalizedNameRequired").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("TenantManagement:TenantStoreLookupInvalid").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("Menu:Tenants").GetString().ShouldNotBeNullOrWhiteSpace();
        }
    }

    [Fact]
    public void Permission_group_solution_and_fody_are_wired()
    {
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Tenants.Application.Contracts/SufiTenantsApplicationContractsModule.cs"))
            .ShouldNotContain("DeletedPermissionGroups");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Tenants.Application.Contracts/TenantsPermissions.cs"))
            .ShouldContain("GroupName = \"SufiTenants\"");

        var slnx = File.ReadAllText(Find("SufiChain.SufiPlatform.Tenants.slnx", "modules/tenants"));
        slnx.ShouldContain("SufiChain.SufiPlatform.Tenants.Application.csproj");
        slnx.ShouldContain("SufiChain.SufiPlatform.Tenants.Domain.Tests.csproj");
        slnx.ShouldContain("SufiChain.SufiPlatform.Tenants.EntityFrameworkCore.Tests.csproj");
        slnx.ShouldNotContain("SufiChain.SufiAbp.TenantManagement");

        File.ReadAllText(Find("SufiChain.SufiPlatform.Tenants.Domain/FodyWeavers.xml"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
        File.ReadAllText(FindTest("SufiChain.SufiPlatform.Tenants.Domain.Tests/FodyWeavers.xml"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
        File.ReadAllText(FindTest("SufiChain.SufiPlatform.Tenants.EntityFrameworkCore.Tests/FodyWeavers.xml"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
    }

    [Fact]
    public void Unique_indexes_release_soft_deleted_database_names_and_subdomains()
    {
        var ef = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.Tenants.EntityFrameworkCore/EntityFrameworkCore/SufiTenantsDbContextModelCreatingExtensions.cs"));
        ef.ShouldContain(".IsUniqueWhere(builder, SufiIndexRule.IsNotNull(\"DatabaseName\"), SufiIndexRule.ActiveRows)");
        ef.ShouldContain(".IsUniqueWhere(builder, SufiIndexRule.IsNotNull(\"PrimarySubdomain\"), SufiIndexRule.ActiveRows)");
        ef.ShouldContain(".IsUniqueForActiveRows(builder)");

        var mongo = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.Tenants.MongoDB/MongoDB/SufiTenantsMongoDbContextExtensions.cs"));
        mongo.ShouldContain("Builders<BsonDocument>.Filter.Eq(\"IsDeleted\", false)");

        var snapshot = File.ReadAllText(FindHost("Migrations/Core/SufiPlatformDbContextModelSnapshot.cs"));
        snapshot.ShouldContain(".HasFilter(\"[DatabaseName] IS NOT NULL AND [IsDeleted] = 0\")");
        snapshot.ShouldContain(".HasFilter(\"[PrimarySubdomain] IS NOT NULL AND [IsDeleted] = 0\")");
        snapshot.ShouldContain(".HasFilter(\"[IsDeleted] = 0\")");
    }

    [Fact]
    public void Tenant_delete_clears_domain_hosts_before_soft_delete()
    {
        File.ReadAllText(Find("SufiChain.SufiPlatform.Tenants.Application/TenantAppService.cs"))
            .ShouldContain("tenant.Domains.Clear();");
    }

    private static string Find(string relativePath, string? moduleRoot = null)
    {
        var root = FindRepoRoot();
        var path = moduleRoot == null
            ? Path.Combine(root, "modules", "tenants", "src", relativePath.Replace('/', Path.DirectorySeparatorChar))
            : Path.Combine(root, moduleRoot.Replace('/', Path.DirectorySeparatorChar), relativePath.Replace('/', Path.DirectorySeparatorChar));
        File.Exists(path).ShouldBeTrue(path);
        return path;
    }

    private static string FindTest(string relativePath)
    {
        var root = FindRepoRoot();
        var path = Path.Combine(root, "test", "tenants", relativePath.Replace('/', Path.DirectorySeparatorChar));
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
