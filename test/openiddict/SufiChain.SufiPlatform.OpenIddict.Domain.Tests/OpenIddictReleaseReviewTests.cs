using System.Text.Json;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.OpenIddict;

public class OpenIddictReleaseReviewTests
{
    [Fact]
    public void OpenIddict_solution_lists_the_current_project_names()
    {
        var slnx = File.ReadAllText(Find("SufiChain.SufiPlatform.OpenIddict.slnx", "modules/openiddict"));
        slnx.ShouldContain("SufiChain.SufiPlatform.OpenIddict.Domain.csproj");
        slnx.ShouldContain("SufiChain.SufiPlatform.Permissions.Domain.OpenIddict.csproj");
        slnx.ShouldNotContain("SufiChain.SufiAbp.OpenIddict");
        slnx.ShouldNotContain("SufiChain.SufiAbp.PermissionManagement");
    }

    [Fact]
    public void Mongo_token_prune_matches_invalid_authorization_ids()
    {
        var mongo = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.OpenIddict.MongoDB/Tokens/MongoOpenIddictTokenRepository.cs"));
        mongo.ShouldContain("authorizationIds.Contains(x.AuthorizationId.Value)");
        mongo.ShouldNotContain("authorizationIds.Contains(x.Id)");

        var ef = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.OpenIddict.EntityFrameworkCore/EntityFrameworkCore/Repositories/EfCoreOpenIddictTokenRepository.cs"));
        ef.ShouldContain("tokenAuthorization.Status != OpenIddictConstants.Statuses.Valid");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.OpenIddict.EntityFrameworkCore/EntityFrameworkCore/OpenIddictDbContextModelCreatingExtensions.cs"))
            .ShouldContain(".HasFilter(\"[IsDeleted] = 0 AND [ClientId] IS NOT NULL\")");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.OpenIddict.EntityFrameworkCore/EntityFrameworkCore/SufiOpenIddictDbContextModelCreatingExtensions.cs"))
            .ShouldContain(".HasFilter(\"[IsDeleted] = 0 AND [Name] IS NOT NULL\")");

        var mongoIndexes = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.OpenIddict.MongoDB/OpenIddictMongoDbContextExtensions.cs"));
        mongoIndexes.ShouldContain("Unique = true");
        mongoIndexes.ShouldContain("Eq(\"IsDeleted\", false)");
        mongoIndexes.ShouldContain("Type(\"ReferenceId\", BsonType.String)");
    }

    [Fact]
    public void Host_initial_unique_indexes_match_the_ef_model()
    {
        var initial = File.ReadAllText(FindHost(
            "Migrations/Core/20261222140634_InitialCore.cs"));
        initial.ShouldContain("IX_SufiOpenIddict.Applications_ClientId");
        initial.ShouldContain("filter: \"[IsDeleted] = 0 AND [ClientId] IS NOT NULL\"");
        initial.ShouldContain("IX_SufiOpenIddict.Scopes_Name");
        initial.ShouldContain("filter: \"[IsDeleted] = 0 AND [Name] IS NOT NULL\"");
        initial.ShouldContain("IX_SufiOpenIddict.Tokens_ReferenceId");
        initial.ShouldContain("filter: \"[ReferenceId] IS NOT NULL\"");

        var snapshot = File.ReadAllText(FindHost(
            "Migrations/Core/SufiPlatformDbContextModelSnapshot.cs"));
        snapshot.ShouldContain(".HasFilter(\"[IsDeleted] = 0 AND [ClientId] IS NOT NULL\")");
        snapshot.ShouldContain(".HasFilter(\"[IsDeleted] = 0 AND [Name] IS NOT NULL\")");
        snapshot.ShouldContain(".HasFilter(\"[ReferenceId] IS NOT NULL\")");
    }

    [Fact]
    public void Product_cultures_keep_the_openiddict_texts()
    {
        foreach (var culture in new[] { "en", "fa", "ar", "es" })
        {
            var path = Find(
                "SufiChain.SufiPlatform.OpenIddict.Domain.Shared/Localization/SufiOpenIddict/" + culture + ".json");
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            var texts = document.RootElement.GetProperty("texts");
            texts.GetProperty("TheOpenIDConnectRequestCannotBeRetrieved").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("TheApplicationDetailsCannotBeFound").GetString().ShouldNotBeNullOrWhiteSpace();
            texts.GetProperty("ApplicationResourcePermissionProviderKeyLookupService").GetString().ShouldNotBeNullOrWhiteSpace();
        }

        using var turkish = JsonDocument.Parse(File.ReadAllText(Find(
            "SufiChain.SufiPlatform.OpenIddict.Domain.Shared/Localization/SufiOpenIddict/tr.json")));
        turkish.RootElement.GetProperty("texts").GetProperty("DoYouWantToGrantAccessToYourData").GetString()
            .ShouldNotBe("Do you want to grant {0} access to your data?");
    }

    [Fact]
    public void Fody_weavers_disable_captured_context()
    {
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.OpenIddict.Domain/FodyWeavers.xml"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.OpenIddict.Domain.Tests/FodyWeavers.xml",
                "test/openiddict"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.OpenIddict.AspNetCore.Tests/FodyWeavers.xml",
                "test/openiddict"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
    }

    private static string Find(string relative, string root = "modules/openiddict/src")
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
