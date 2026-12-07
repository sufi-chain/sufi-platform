using SufiChain.SufiPlatform.ShortLinks.Features;
using SufiChain.SufiPlatform.ShortLinks.Localization;
using SufiChain.SufiPlatform.ShortLinks.Permissions;
using SufiChain.SufiPlatform.UI.Navigation;

namespace SufiChain.SufiPlatform.ShortLinks.Blazor.Menus;

public class ShortLinksMenuContributor : IMenuContributor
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
        var administrationMenu = context.Menu.GetAdministration();
        var l = context.GetLocalizer<SufiShortLinksResource>();
        
        administrationMenu.AddItem(new ApplicationMenuItem(
            ShortLinksMenus.ShortLinks,
            l["Menu:SufiShortLinks"],
            url: "/panel/admin/short-links",
            icon: "link",
            order: 15,
            requiredPermissionName: ShortLinksPermissions.ShortLinks.Default
        ).RequireFeatures(SufiShortLinksFeatures.Enable, SufiShortLinksFeatures.ShortLinks));
    }
}