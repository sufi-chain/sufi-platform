using SufiChain.SufiPlatform.SufiForms.Features;
using SufiChain.SufiPlatform.SufiForms.Localization;
using SufiChain.SufiPlatform.SufiForms.Permissions;
using SufiChain.SufiPlatform.UI.Navigation;

namespace SufiChain.SufiPlatform.SufiForms.Blazor.Menus;

public class FormsMenuContributor : IMenuContributor
{
    public Task ConfigureMenuAsync(MenuConfigurationContext context)
    {
        if (context.Menu.Name != StandardMenus.Main)
        {
            return Task.CompletedTask;
        }

        var l = context.GetLocalizer<SufiFormsResource>();
        var administration = context.Menu.GetAdministration();

        if (context.Menu.Items.All(item => item.Name != FormsMenuNames.Records))
        {
            context.Menu.AddItem(new ApplicationMenuItem(
                FormsMenuNames.Records,
                l["Menu:SufiForms"],
                url: "/panel/forms/records",
                icon: "form",
                order: 46
            ).RequirePermissions(SufiFormsPermissions.Records.Default)
             .RequireFeatures(SufiFormsFeatures.Enable));
        }

        if (administration.Items.All(item => item.Name != FormsMenuNames.Definitions))
        {
            administration.AddItem(new ApplicationMenuItem(
                FormsMenuNames.Definitions,
                l["Menu:SufiForms.Definitions"],
                url: "/panel/admin/forms/definitions",
                icon: "layers",
                order: 11
            ).RequirePermissions(SufiFormsPermissions.Forms.Default)
             .RequireFeatures(SufiFormsFeatures.Enable));
        }

        return Task.CompletedTask;
    }
}

public static class FormsMenuNames
{
    public const string GroupName = "SufiForms";
    public const string Definitions = GroupName + ".Definitions";
    public const string Records = GroupName + ".Records";
}
