using System.Reflection;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Shouldly;
using SufiChain.SufiPlatform.SufiAI.Application.MCP.Servers;
using SufiChain.SufiPlatform.SufiAI.Application.MCP.Tools;
using SufiChain.SufiPlatform.SufiAI.Controllers;
using SufiChain.SufiPlatform.SufiAI.Permissions;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI;

public class AIModuleReviewTests
{
    [Fact]
    public void Ai_solution_lists_provider_projects()
    {
        var slnx = File.ReadAllText(AiPath("SufiChain.SufiPlatform.SufiAI.slnx"));
        slnx.ShouldContain("SufiChain.SufiPlatform.SufiAI.Provider.AvalAI");
        slnx.ShouldContain("SufiChain.SufiPlatform.SufiAI.Provider.HuggingFace");
        slnx.ShouldContain("SufiChain.SufiPlatform.SufiAI.Provider.Liara");
        slnx.ShouldContain("SufiChain.SufiPlatform.SufiAI.Provider.OpenRouter");
    }

    [Theory]
    [InlineData("en")]
    [InlineData("fa")]
    [InlineData("ar")]
    [InlineData("es")]
    public void Ai_localization_includes_review_error_codes(string culture)
    {
        var path = AiPath(
            "src",
            "SufiChain.SufiPlatform.SufiAI.Domain.Shared",
            "Localization",
            "AI",
            culture + ".json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var texts = document.RootElement.GetProperty("texts");
        foreach (var key in new[]
                 {
                     "AI:WorkspaceNameAlreadyExists",
                     "AI:TenantRequired",
                     "AI:MCPStdioConfigInvalid",
                     "AI:MCPHttpConfigInvalid",
                     "AI:MCPToolNotFound",
                     "AI:InvalidTokenPricing",
                     "AI:FeatureDisabled",
                     "AI:FileNotFound"
                 })
        {
            texts.TryGetProperty(key, out var value).ShouldBeTrue(key);
            value.GetString().ShouldNotBeNullOrWhiteSpace();
        }

        var keys = texts.EnumerateObject().Select(property => property.Name).ToList();
        keys.Count.ShouldBe(keys.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void Ai_fody_weavers_disable_captured_synchronization_context()
    {
        foreach (var weaver in Directory.GetFiles(AiPath(), "FodyWeavers.xml", SearchOption.AllDirectories)
                     .Concat(Directory.GetFiles(TestPath(), "FodyWeavers.xml", SearchOption.AllDirectories)))
        {
            File.ReadAllText(weaver).ShouldContain("ContinueOnCapturedContext=\"false\"");
        }
    }

    [Fact]
    public void Mcp_mutations_require_child_permissions()
    {
        typeof(MCPToolAppService).GetMethod(nameof(MCPToolAppService.ExecuteToolAsync))!
            .GetCustomAttribute<AuthorizeAttribute>()!.Policy.ShouldBe(AIPermissions.MCPTools.Execute);
        typeof(MCPToolAppService).GetMethod(nameof(MCPToolAppService.RefreshToolRegistryAsync))!
            .GetCustomAttribute<AuthorizeAttribute>()!.Policy.ShouldBe(AIPermissions.MCPTools.Manage);
        typeof(MCPServerAppService).GetMethod(nameof(MCPServerAppService.CreateAsync))!
            .GetCustomAttribute<AuthorizeAttribute>()!.Policy.ShouldBe(AIPermissions.MCPServers.Create);
        typeof(MCPServerAppService).GetMethod(nameof(MCPServerAppService.UpdateAsync))!
            .GetCustomAttribute<AuthorizeAttribute>()!.Policy.ShouldBe(AIPermissions.MCPServers.Edit);
        typeof(MCPServerAppService).GetMethod(nameof(MCPServerAppService.DeleteAsync))!
            .GetCustomAttribute<AuthorizeAttribute>()!.Policy.ShouldBe(AIPermissions.MCPServers.Delete);
        typeof(MCPToolController).GetMethod(nameof(MCPToolController.ExecuteToolAsync))!
            .GetCustomAttribute<AuthorizeAttribute>()!.Policy.ShouldBe(AIPermissions.MCPTools.Execute);
        typeof(MCPServerController).GetMethod(nameof(MCPServerController.CreateAsync))!
            .GetCustomAttribute<AuthorizeAttribute>()!.Policy.ShouldBe(AIPermissions.MCPServers.Create);
    }

    [Fact]
    public void Unique_indexes_release_soft_deleted_workspace_and_mcp_keys()
    {
        var ef = File.ReadAllText(AiPath(
            "src",
            "SufiChain.SufiPlatform.SufiAI.EntityFrameworkCore",
            "EntityFrameworkCore",
            "AIDbContextModelCreatingExtensions.cs"));
        ef.ShouldContain(".IsUniqueForActiveRows(builder)");
        ef.ShouldNotContain("SufiIndexRule.IsNotNull(\"TenantId\")");

        var mongo = File.ReadAllText(AiPath(
            "src",
            "SufiChain.SufiPlatform.SufiAI.MongoDB",
            "MongoDB",
            "AIMongoDbContextExtensions.cs"));
        mongo.ShouldContain("PartialFilterExpression = Builders<BsonDocument>.Filter.Eq(\"IsDeleted\", false)");
    }

    [Fact]
    public void Standalone_host_uses_current_blazor_modules_and_theme_layout()
    {
        var host = File.ReadAllText(AiPath(
            "host",
            "SufiChain.SufiPlatform.SufiAI.Blazor.Host",
            "SufiAIBlazorHostModule.cs"));
        host.ShouldContain("SufiAccountBlazorModule");
        host.ShouldContain("SufiThemeBlazorServerModule");
        host.ShouldNotContain("SufiAccountBlazorServerModule");
        File.ReadAllText(AiPath("host", "SufiChain.SufiPlatform.SufiAI.Blazor.Host", "App.razor"))
            .ShouldContain("SideMenuLayout");
    }

    private static string AiPath(params string[] parts)
    {
        return Path.Combine(new[] { RepoRoot(), "modules", "ai" }.Concat(parts).ToArray());
    }

    private static string TestPath()
    {
        return Path.Combine(RepoRoot(), "test", "ai");
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "modules", "ai")))
        {
            dir = dir.Parent;
        }

        dir.ShouldNotBeNull();
        return dir.FullName;
    }
}
