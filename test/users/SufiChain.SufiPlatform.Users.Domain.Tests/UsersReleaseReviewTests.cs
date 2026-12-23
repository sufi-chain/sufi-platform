using System.Text.Json;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.Users;

public class UsersReleaseReviewTests
{
    [Fact]
    public void Product_cultures_localize_lookup_and_permission_keys()
    {
        var required = new[]
        {
            "Permission:Users",
            "Permission:UserLookup",
            "SelectUser",
            "SelectUsers",
            "SearchUsers",
            "NoUsersFound",
            "UserName",
            "Email",
            "PhoneNumber"
        };

        foreach (var culture in new[] { "en", "fa", "ar", "es" })
        {
            var path = Find(
                "SufiChain.SufiPlatform.Users.Domain.Shared/Localization/Users/" + culture + ".json");
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            document.RootElement.GetProperty("culture").GetString().ShouldBe(culture);
            var texts = document.RootElement.GetProperty("texts");
            foreach (var key in required)
            {
                texts.GetProperty(key).GetString().ShouldNotBeNullOrWhiteSpace();
            }
        }
    }

    [Fact]
    public void Lookup_contract_permissions_solution_and_fody_are_wired()
    {
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Users.Application.Contracts/IUserLookupAppService.cs"))
            .ShouldContain("IUserLookupAppService : IApplicationService");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Users.Application/UserLookupAppService.cs"))
            .ShouldContain("[Authorize(UsersPermissions.UserLookup.Default)]");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Users.Application.Contracts/Permissions/UsersPermissions.cs"))
            .ShouldContain("GroupName = \"SufiUsers\"");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Users.Application.Contracts/SufiUsersApplicationContractsModule.cs"))
            .ShouldNotContain("DeletedPermissionGroups");

        var slnx = File.ReadAllText(Find("SufiChain.SufiPlatform.Users.slnx", "modules/users"));
        slnx.ShouldContain("SufiChain.SufiPlatform.Users.Application.csproj");
        slnx.ShouldContain("SufiChain.SufiPlatform.Users.Application.Contracts.csproj");
        slnx.ShouldContain("SufiChain.SufiPlatform.Users.Blazor.Public.csproj");
        slnx.ShouldContain("SufiChain.SufiPlatform.Users.Domain.Tests.csproj");
        slnx.ShouldContain("SufiChain.SufiPlatform.Users.Application.Tests.csproj");
        slnx.ShouldNotContain("SufiChain.SufiAbp.Users");

        File.ReadAllText(Find("SufiChain.SufiPlatform.Users.Abstractions/FodyWeavers.xml"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
        File.ReadAllText(Find("SufiChain.SufiPlatform.Users.Application/FodyWeavers.xml"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
        File.ReadAllText(Find("SufiChain.SufiPlatform.Users.Application.Contracts/FodyWeavers.xml"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
        File.ReadAllText(Find("SufiChain.SufiPlatform.Users.Blazor.Public/FodyWeavers.xml"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
        File.ReadAllText(FindTest("SufiChain.SufiPlatform.Users.Domain.Tests/FodyWeavers.xml"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
        File.ReadAllText(FindTest("SufiChain.SufiPlatform.Users.Application.Tests/FodyWeavers.xml"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
    }

    private static string Find(string relativePath, string? moduleRoot = null)
    {
        var root = FindRepoRoot();
        var path = moduleRoot == null
            ? Path.Combine(root, "modules", "users", "src", relativePath.Replace('/', Path.DirectorySeparatorChar))
            : Path.Combine(root, moduleRoot.Replace('/', Path.DirectorySeparatorChar), relativePath.Replace('/', Path.DirectorySeparatorChar));
        File.Exists(path).ShouldBeTrue(path);
        return path;
    }

    private static string FindTest(string relativePath)
    {
        var root = FindRepoRoot();
        var path = Path.Combine(root, "test", "users", relativePath.Replace('/', Path.DirectorySeparatorChar));
        File.Exists(path).ShouldBeTrue(path);
        return path;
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
