using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Playground.Tests;

/// <summary>
/// Inbox assistants must include IranMcp rows by source key, not by «ایران‌ام‌سی‌پی» name prefix.
/// </summary>
public class IranMcpInboxSourceFilterTests
{
    [Fact]
    public void Public_active_iranmcp_without_name_prefix_matches_catalog_scope()
    {
        var definition = new HooshvareDefinition(
            Guid.NewGuid(),
            tenantId: null,
            sourceModule: "SufiAI.Hooshvare",
            displayName: "دستیار استخدام و حقوق",
            kind: HooshvareKind.Assistant,
            purpose: "IranMcpHiring",
            workspaceId: Guid.NewGuid(),
            systemPrompt: "Help with hiring.",
            persistChatSession: false,
            isPublic: true,
            key: "IranMcp:Hiring",
            isStatic: true,
            defaultEnabled: true);

        Assert.DoesNotContain("ایران‌ام‌سی‌پی", definition.DisplayName);
        Assert.True(IranMcpJobHooshvareAccess.IsIranMcpKey(definition.Key));
        Assert.True(IranMcpCatalogScope.Matches(definition, new GetHooshvareCatalogInput
        {
            Kind = HooshvareKind.Assistant,
            IncludePublicOnly = true
        }));
    }

    [Fact]
    public void Non_iranmcp_key_is_not_treated_as_iranmcp_source()
    {
        Assert.False(IranMcpJobHooshvareAccess.IsIranMcpKey("HelpDesk:Daily"));
        Assert.False(IranMcpJobHooshvareAccess.IsIranMcpKey(null));
    }
}
