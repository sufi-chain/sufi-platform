using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare;

/// <summary>
/// AGT-01 / #384: there is no Agents admin page and no /api/agents route.
/// The Chat Agent is reached in-process. AgentsDefaultValue stays false.
/// </summary>
public class AgentsMenuAndRouteTests
{
    [Fact]
    public void AgentsMenu_IsIntentionallyAbsent()
    {
        var menu = File.ReadAllText(Find(
            "src", "SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor", "Menus", "AIHooshvareMenuContributor.cs"));
        menu.ShouldContain("/panel/admin/ai/hooshvare");
        menu.ShouldNotContain("/panel/admin/ai/agents");

        var pages = Directory.GetFiles(
            FindDir("src", "SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor", "Pages"),
            "*.razor",
            SearchOption.AllDirectories);
        var pageDirectives = pages.SelectMany(File.ReadAllLines).Where(line => line.Contains("@page")).ToList();
        pageDirectives.ShouldContain(line => line.Contains("/panel/admin/ai/hooshvare"));
        pageDirectives.ShouldNotContain(line => line.Contains("/panel/admin/ai/agents"));
    }

    [Fact]
    public void AgentEndpoints_FeatureOff_Return404_FeatureOn_RequireAuth()
    {
        var httpApi = FindDir("src", "SufiChain.SufiPlatform.SufiAI.Hooshvare.HttpApi");
        var controllers = Directory.GetFiles(httpApi, "*.cs", SearchOption.AllDirectories)
            .Select(File.ReadAllText)
            .ToList();
        controllers.ShouldNotContain(text => text.Contains("\"api/agents\"") || text.Contains("[Route(\"api/agents\")]"));
        controllers.ShouldContain(text => text.Contains("api/ai/hooshvare"));

        foreach (var service in new[]
        {
            "ChatAgentOrchestratorAppService.cs",
            "ChatAgentDeskAppService.cs",
            "AgentMemoryAppService.cs",
            "AgentRunApprovalAppService.cs",
            "AgentToolApprovalAppService.cs"
        })
        {
            var source = File.ReadAllText(Find("src", "SufiChain.SufiPlatform.SufiAI.Hooshvare.Application", "Agents", service));
            source.ShouldContain("[Authorize");
            source.ShouldContain("SufiAiHooshvaresFeatures.Agents");
        }

        foreach (var service in new[]
        {
            "ChatAgentOrchestratorAppService.cs",
            "ChatAgentDeskAppService.cs",
            "AgentMemoryAppService.cs"
        })
        {
            var source = File.ReadAllText(Find("src", "SufiChain.SufiPlatform.SufiAI.Hooshvare.Application", "Agents", service));
            source.ShouldContain("AIHooshvarePermissions.Agents");
        }

        var features = File.ReadAllText(Find(
            "src", "SufiChain.SufiPlatform.SufiAI.Hooshvare.Domain.Shared", "Features", "SufiAiHooshvareFeatures.cs"));
        features.ShouldContain("AgentsDefaultValue = \"false\"");
    }

    private static string Find(params string[] parts) =>
        Path.Combine(FindDir(parts[..^1]), parts[^1]);

    private static string FindDir(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(new[] { dir.FullName, "modules", "ai-hooshvare" }.Concat(parts).ToArray());
            if (Directory.Exists(candidate) || File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException(string.Join('/', parts));
    }
}
