using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiAI.Features;
using Volo.Abp.MultiTenancy;
using SufiChain.SufiPlatform.SufiAI.Localization;
using SufiChain.SufiPlatform.SufiAI.Permissions;
using SufiChain.SufiPlatform.UI.Navigation;

namespace SufiChain.SufiPlatform.SufiAI.Blazor.Menus;

/// <summary>
/// Menu contributor for AI Management module.
/// </summary>
public class AIMenuContributor : IMenuContributor
{
    public Task ConfigureMenuAsync(MenuConfigurationContext context)
    {
        if (context.Menu.Name == StandardMenus.Main)
        {
            ConfigureMainMenu(context);
        }

        return Task.CompletedTask;
    }

    private static void ConfigureMainMenu(MenuConfigurationContext context)
    {
        var l = context.GetLocalizer<AIResource>();
        var administration = context.Menu.GetAdministration();
        var aiMenu = administration.Items.FirstOrDefault(item => item.Name == AIMenus.GroupName);
        if (aiMenu == null)
        {
            aiMenu = new ApplicationMenuItem(
                AIMenus.GroupName,
                l["Menu:SufiAI"],
                icon: "sparkles",
                order: 9)
            {
                IsCollapsed = false
            };
            administration.AddItem(aiMenu);
        }

        aiMenu.Order = 9;

        aiMenu.RequireFeatures(SufiAIFeatures.Enable);

        aiMenu.AddItem(new ApplicationMenuItem(
                AIMenus.Workspaces,
                l["Menu:Workspaces"],
                url: "/panel/admin/ai/workspaces",
                icon: "workspace",
                order: -1
            ).RequirePermissions(AIPermissions.Workspaces.Default)
            .RequireFeatures(SufiAIFeatures.Enable, SufiAIFeatures.Workspaces));

        aiMenu.AddItem(new ApplicationMenuItem(
                AIMenus.WorkspaceChat,
                l["Menu:WorkspaceChat"],
                url: "/panel/admin/ai/chat",
                icon: "chat",
                order: 0
            ).RequirePermissions(AIPermissions.WorkspaceChat.Default)
            .RequireFeatures(SufiAIFeatures.Enable, SufiAIFeatures.Chat));

        aiMenu.AddItem(new ApplicationMenuItem(
                AIMenus.UsageAnalytics,
                l["Menu:UsageAnalytics"],
                url: "/panel/admin/ai/usage-analytics",
                icon: "chart-bar",
                order: 4
            ).RequirePermissions(AIPermissions.AI.Default)
            .RequireFeatures(SufiAIFeatures.Enable, SufiAIFeatures.UsageAnalytics));

        aiMenu.AddItem(new ApplicationMenuItem(
                AIMenus.McpToolCallAudit,
                l["Menu:McpToolCallAudit"],
                url: "/panel/admin/ai/mcp-tool-calls",
                icon: "list",
                order: 4
            ).RequirePermissions(AIPermissions.McpAudit.Default)
            .RequireFeatures(SufiAIFeatures.Enable, SufiAIFeatures.MCP));

        var ragMenu = new ApplicationMenuItem(
                AIMenus.RAGGroup,
                l["Menu:RAG"],
                icon: "rag",
                order: 5
            ).RequirePermissions(AIPermissions.RAG.Default)
            .RequireFeatures(SufiAIFeatures.Enable, SufiAIFeatures.RAG);

            ragMenu.AddItem(new ApplicationMenuItem(
                AIMenus.RAGSearch,
                l["Menu:RAGSearch"],
                url: "/panel/admin/ai/rag",
                icon: "search",
                order: 1
            ).RequirePermissions(AIPermissions.RAG.Default)
            .RequireFeatures(SufiAIFeatures.Enable, SufiAIFeatures.RAG));

            ragMenu.AddItem(new ApplicationMenuItem(
                AIMenus.IndexingStatus,
                l["Menu:IndexingStatus"],
                url: "/panel/admin/ai/indexing-status",
                icon: "activity",
                order: 2
            ).RequirePermissions(AIPermissions.RAG.Default)
            .RequireFeatures(SufiAIFeatures.Enable, SufiAIFeatures.RAG));

        aiMenu.AddItem(ragMenu);

        // Host administration only. A tenant circuit must not see MCP servers or tools.
        var currentTenant = context.ServiceProvider.GetService<ICurrentTenant>();
        if (currentTenant?.IsAvailable != true)
        {
            var mcpMenu = new ApplicationMenuItem(
                AIMenus.MCPGroup,
                l["Menu:MCP"],
                icon: "mcp",
                order: 6
            ).RequirePermissions(AIPermissions.MCPTools.Default)
            .RequireFeatures(SufiAIFeatures.Enable, SufiAIFeatures.MCP);

            mcpMenu.AddItem(new ApplicationMenuItem(
                AIMenus.MCPTools,
                l["Menu:MCPTools"],
                url: "/panel/admin/ai/mcp-tools",
                icon: "wrench",
                order: 1
            ).RequirePermissions(AIPermissions.MCPTools.Default)
            .RequireFeatures(SufiAIFeatures.Enable, SufiAIFeatures.MCP));

            mcpMenu.AddItem(new ApplicationMenuItem(
                AIMenus.MCPServers,
                l["Menu:MCPServers"],
                url: "/panel/admin/ai/mcp-servers",
                icon: "server",
                order: 2
            ).RequirePermissions(AIPermissions.MCPServers.Default)
            .RequireFeatures(SufiAIFeatures.Enable, SufiAIFeatures.MCP));

            aiMenu.AddItem(mcpMenu);
        }
    }
}

/// <summary>
/// Menu name constants for AI Management module.
/// </summary>
public static class AIMenus
{
    public const string GroupName = "SufiAI";
    
    // Standalone items
    public const string Workspaces = GroupName + ".Workspaces";
    public const string ModelConfigurations = GroupName + ".ModelConfigurations";
    
    public const string WorkspaceChat = GroupName + ".WorkspaceChat";
    
    public const string UsageAnalytics = GroupName + ".UsageAnalytics";
    
    // RAG group
    public const string RAGGroup = GroupName + ".RAG";
    public const string RAGSearch = RAGGroup + ".RAGSearch";
    public const string IndexingStatus = RAGGroup + ".IndexingStatus";
    
    // MCP group
    public const string MCPGroup = GroupName + ".MCP";
    public const string MCPTools = MCPGroup + ".MCPTools";
    public const string MCPServers = MCPGroup + ".MCPServers";
    public const string McpToolCallAudit = GroupName + ".McpToolCallAudit";
}
