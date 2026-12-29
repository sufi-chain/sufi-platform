using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiAI.Hooshvare;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Launchers;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using SufiChain.SufiPlatform.UI.Navigation;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Menus;

/// <summary>
/// Own rail for the signed-in user's chat agents. Setup for hooshvares stays on Administration.
/// </summary>
public class ChatAgentMenuContributor : IMenuContributor
{
    public const string MenuName = "ChatAgents";

    public async Task ConfigureMenuAsync(MenuConfigurationContext context)
    {
        if (context.Menu.Name != StandardMenus.Main)
        {
            return;
        }

        var l = context.GetLocalizer<AIHooshvareResource>();
        var agents = context.Menu.Items.FirstOrDefault(item => item.Name == MenuName);
        if (agents == null)
        {
            agents = new ApplicationMenuItem(
                MenuName,
                l["Hooshvare:ChatAgent"],
                icon: "bot",
                order: 22)
            {
                IsCollapsed = false
            };
            agents.RequireFeatures(SufiAiHooshvaresFeatures.Agents)
                .RequirePermissions(ChatPermissions.Inbox.User, AIHooshvarePermissions.Agents);
            context.Menu.AddItem(agents);
        }

        if (agents.Items.Any(item => item.Name == MenuName + ".List"))
        {
            return;
        }

        agents.AddItem(Gate(new ApplicationMenuItem(
            MenuName + ".List",
            l["Hooshvare:AgentList"],
            url: GlobalAiLauncherPolicy.FullPageRoute,
            icon: "bot",
            order: 1)));
        agents.AddItem(Gate(new ApplicationMenuItem(
            MenuName + ".Home",
            l["Hooshvare:ChatAgent"],
            url: GlobalAiLauncherPolicy.FullPageRoute + "/home",
            icon: "bot",
            order: 2)));

        try
        {
            var desk = context.ServiceProvider.GetRequiredService<IChatAgentDeskAppService>();
            var mine = await desk.GetMineAsync();
            var order = 3;
            foreach (var agent in mine.Where(item => !item.IsDefault && !string.IsNullOrWhiteSpace(item.Key)))
            {
                agents.AddItem(Gate(new ApplicationMenuItem(
                    MenuName + "." + agent.Key,
                    agent.Name,
                    url: GlobalAiLauncherPolicy.FullPageRoute + "/" + agent.Key,
                    icon: "bot",
                    order: order++)));
            }
        }
        catch (Exception)
        {
            // The home link still opens the agent. A desk failure must not drop the rail.
        }
    }

    private static ApplicationMenuItem Gate(ApplicationMenuItem item) =>
        item.RequireFeatures(SufiAiHooshvaresFeatures.Agents)
            .RequirePermissions(ChatPermissions.Inbox.User, AIHooshvarePermissions.Agents);
}
