using SufiChain.SufiPlatform.SufiAI.Blazor.Pages.AI;
using SufiChain.SufiPlatform.SufiAI.MCP.Tools;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Blazor.Tests;

public class McpToolGridFilterTests
{
    [Fact]
    public void Type_Internal_matches_without_second_enter()
    {
        var tools = new[]
        {
            new MCPToolDto { Name = "a", ToolType = "Internal", Source = "core" },
            new MCPToolDto { Name = "b", ToolType = "External", Source = "bridge" }
        };

        var filtered = McpToolGridFilter.Apply(tools, "Internal", null);
        filtered.Count.ShouldBe(1);
        filtered[0].Name.ShouldBe("a");
    }

    [Fact]
    public void Source_matches_on_partial_text()
    {
        var tools = new[]
        {
            new MCPToolDto { Name = "a", ToolType = "Internal", Source = "helpdesk.livechat" }
        };

        McpToolGridFilter.Apply(tools, null, "live").ShouldHaveSingleItem();
        McpToolGridFilter.Contains("helpdesk.livechat", "LIVE").ShouldBeTrue();
    }
}
