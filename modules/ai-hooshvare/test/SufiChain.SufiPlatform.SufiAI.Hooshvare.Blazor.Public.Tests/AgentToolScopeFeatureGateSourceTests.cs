using System;
using System.IO;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Tests;

/// <summary>
/// AGT-13 / #384: Agent tool-scope and approval binding UI stay behind SufiAI.Hooshvare.Agents.
/// </summary>
public class AgentToolScopeFeatureGateSourceTests
{
    private const string Editor =
        "modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor/Pages/AI/Hooshvare/HooshvareEditorPage";

    private const string DefinitionAppService =
        "modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Application/Hooshvare/HooshvareDefinitionAppService.cs";

    [Fact]
    public void Editor_hides_agent_binding_while_agents_feature_is_off()
    {
        var markup = Read(Editor + ".razor");
        var code = Read(Editor + ".razor.cs");

        Assert.Contains("_agentsFeatureEnabled", markup);
        Assert.Contains("HooshvareApprovalRulesPanel", markup);
        Assert.Contains("SufiAiHooshvaresFeatures.Agents", code);
        Assert.Contains("_agentsFeatureEnabled ? _editAgentToolScope : null", code);
    }

    [Fact]
    public void Definition_app_service_refuses_agent_tool_scope_while_agents_is_off()
    {
        var source = Read(DefinitionAppService);
        Assert.Contains("ApplyAgentToolScopeAsync", source);
        Assert.Contains("SufiAiHooshvaresFeatures.Agents", source);
        Assert.Contains("AIHooshvareErrorCodes.AgentNotInPlan", source);
    }

    private static string Read(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, relative.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relative);
    }
}
