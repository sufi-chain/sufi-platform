using SufiChain.SufiPlatform.SufiAI.Hooshvare;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Permissions;
using SufiChain.SufiPlatform.UI.Navigation;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Menus;

public class AIHooshvareMenuContributor : IMenuContributor
{
    public virtual Task ConfigureMenuAsync(MenuConfigurationContext context)
    {
        if (context.Menu.Name != StandardMenus.Main)
        {
            return Task.CompletedTask;
        }

        var l = context.GetLocalizer<AIHooshvareResource>();
        var administration = context.Menu.GetAdministration();
        var aiMenu = administration.Items.FirstOrDefault(item => item.Name == AIHooshvareMenus.GroupName);
        if (aiMenu == null)
        {
            aiMenu = new ApplicationMenuItem(
                AIHooshvareMenus.GroupName,
                l["Menu:AIHooshvare"],
                icon: "sparkles",
                order: 9)
            {
                IsCollapsed = false
            };
            administration.AddItem(aiMenu);
        }

        aiMenu.DisplayName = l["Menu:AIHooshvare"];
        aiMenu.Icon ??= "sparkles";
        aiMenu.Url = null;

        if (aiMenu.Items.All(item => item.Name != AIHooshvareMenus.Hooshvares))
        {
            aiMenu.AddItem(new ApplicationMenuItem(
                    AIHooshvareMenus.Hooshvares,
                    l["Menu:AIHooshvare"],
                    url: "/panel/admin/ai/hooshvare",
                    icon: "sparkles",
                    order: 0)
                .RequirePermissions(AIHooshvarePermissions.Default));
        }

        return Task.CompletedTask;
    }
}
