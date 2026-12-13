using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Playground.Tests;

/// <summary>
/// List Status and edit switches must read the same persisted IsEnabled / IsPublic flags.
/// </summary>
public class HooshvareDefinitionStatusConsistencyTests
{
    [Fact]
    public void List_dto_matches_persisted_active_and_public_flags_after_save()
    {
        var definition = new HooshvareDefinition(
            Guid.NewGuid(),
            tenantId: null,
            sourceModule: "Custom",
            displayName: "Status check",
            kind: HooshvareKind.Assistant,
            purpose: "Assistant",
            workspaceId: Guid.NewGuid(),
            systemPrompt: "Reply briefly.",
            persistChatSession: false,
            isPublic: false,
            key: null,
            isStatic: false,
            defaultEnabled: false);

        definition.Enable();
        definition.SetVisibility(isPublic: true);

        var listDto = HooshvareDefinitionMapper.ToListDto(definition);
        var editDto = HooshvareDefinitionMapper.ToDto(definition);

        Assert.True(listDto.IsEnabled);
        Assert.True(listDto.IsPublic);
        Assert.Equal(listDto.IsEnabled, editDto.IsEnabled);
        Assert.Equal(listDto.IsPublic, editDto.IsPublic);
        // DefaultEnabled is seed metadata only; Status badges must not use it.
        Assert.False(listDto.DefaultEnabled);
        Assert.NotEqual(listDto.IsEnabled, listDto.DefaultEnabled);
    }

    [Fact]
    public void List_dto_shows_mcp_count_and_temperature()
    {
        var definition = new HooshvareDefinition(
            Guid.NewGuid(),
            tenantId: null,
            sourceModule: "Custom",
            displayName: "Grid",
            kind: HooshvareKind.Assistant,
            purpose: "Assistant",
            workspaceId: Guid.NewGuid(),
            systemPrompt: "Reply briefly.",
            persistChatSession: false);
        definition.SetRuntimeOptions(new HooshvareRuntimeOptions
        {
            Temperature = 0.4f,
            UseMcpTools = true,
            AllowedMcpToolNames = new List<string> { "cms.search", "cms.seo" }
        });

        var listDto = HooshvareDefinitionMapper.ToListDto(definition);

        Assert.Equal(2, listDto.McpCount);
        Assert.Equal(0.4f, listDto.Temperature);
    }
}
