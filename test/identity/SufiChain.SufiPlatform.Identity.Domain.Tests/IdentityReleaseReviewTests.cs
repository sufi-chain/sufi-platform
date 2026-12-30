using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.Identity;

public class IdentityReleaseReviewTests
{
    [Fact]
    public void Soft_deleted_user_unique_keys_are_released_and_link_users_stay_unique()
    {
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Identity.EntityFrameworkCore/EntityFrameworkCore/SufiIdentityDbContextModelCreatingExtensions.cs"))
            .ShouldContain(".IsUniqueForHostRows(builder, SufiIndexRule.ActiveRows)");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Identity.EntityFrameworkCore/EntityFrameworkCore/SufiIdentityDbContextModelCreatingExtensions.cs"))
            .ShouldContain(".IsUniqueWhere(builder, SufiIndexRule.IsNotNull(\"TenantId\"), SufiIndexRule.ActiveRows)");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Identity.MongoDB/MongoDB/SufiIdentityMongoDbContextExtensions.cs"))
            .ShouldContain("PartialFilterExpression = Builders<BsonDocument>.Filter.Eq(\"IsDeleted\", false)");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Identity.EntityFrameworkCore/EntityFrameworkCore/SufiIdentityDbContextModelCreatingExtensions.cs"))
            .ShouldContain("b.HasIndex(x => new { x.SourceUserId, x.SourceTenantId, x.TargetUserId, x.TargetTenantId }).IsUnique();");
    }

    [Fact]
    public void Identity_solution_lists_the_current_project_names()
    {
        var slnx = File.ReadAllText(Find("SufiChain.SufiPlatform.Identity.slnx", "modules/identity"));
        slnx.ShouldContain("SufiChain.SufiPlatform.Identity.Application.csproj");
        slnx.ShouldContain("SufiChain.SufiPlatform.Permissions.Domain.Identity.csproj");
        slnx.ShouldNotContain("SufiChain.SufiAbp.Identity");
        slnx.ShouldNotContain("SufiChain.SufiAbp.PermissionManagement");
    }

    [Fact]
    public void Permission_group_SufiIdentity_is_not_deleted()
    {
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Identity.Application.Contracts/SufiIdentityApplicationContractsModule.cs"))
            .ShouldNotContain("DeletedPermissionGroups");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Identity.Application.Contracts/Permissions/IdentityPermissions.cs"))
            .ShouldContain("GroupName = \"SufiIdentity\"");
    }

    [Fact]
    public void Organization_unit_move_and_duplicate_errors_are_protected()
    {
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Identity.Application/OrganizationUnits/OrganizationUnitAppService.cs"))
            .ShouldContain("[Authorize(IdentityPermissions.OrganizationUnits.Update)]");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Identity.Application/IdentityRoleAppService.cs"))
            .ShouldContain("result.CheckErrors();");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Identity.Application/Integration/OrganizationUnitIntegrationService.cs"))
            .ShouldContain("[Authorize(IdentityPermissions.OrganizationUnits.Default)]");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Identity.Blazor.Public/Components/SufiRoleLookupInlineComponentBase.cs"))
            .ShouldContain("IIdentityRoleLookupAppService");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Identity.Blazor.Public/Components/SufiOrganizationUnitLookupInlineComponentBase.cs"))
            .ShouldContain("IOrganizationUnitLookupAppService");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Identity.Application/IdentityRoleLookupAppService.cs"))
            .ShouldContain("[AllowAnonymous]");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Identity.Application/OrganizationUnits/OrganizationUnitLookupAppService.cs"))
            .ShouldContain("[AllowAnonymous]");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Identity.Domain.Shared/SufiIdentityDomainSharedModule.cs"))
            .ShouldContain("MapCodeNamespace(\"SufiIdentity\"");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Identity.Domain.Shared/SufiIdentityDomainSharedModule.cs"))
            .ShouldContain("MapCodeNamespace(\"Identity\"");
    }

    [Fact]
    public void Missing_locale_keys_are_present_in_every_culture()
    {
        foreach (var culture in new[] { "en", "fa", "ar", "es" })
        {
            var json = File.ReadAllText(Find(
                $"Localization/Identity/{culture}.json",
                "modules/identity/src/SufiChain.SufiPlatform.Identity.Domain.Shared"));
            json.ShouldContain("\"SufiIdentity:DuplicateOrganizationUnitDisplayName\":");
            json.ShouldContain("\"Identity:DuplicateClaimType\":");
        }
    }

    [Fact]
    public void Fody_weavers_disable_captured_context()
    {
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Identity.Application/FodyWeavers.xml"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Identity.Domain.Tests/FodyWeavers.xml",
                "test/identity"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Identity.EntityFrameworkCore.Tests/FodyWeavers.xml",
                "test/identity"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
    }

    private static string Find(string relative, string root = "modules/identity/src")
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, root, relative);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException(relative);
    }
}
