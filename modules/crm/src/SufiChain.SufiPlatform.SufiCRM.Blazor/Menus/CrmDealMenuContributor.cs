using SufiChain.SufiPlatform.SufiCRM.Contacts.Menus;
using SufiChain.SufiPlatform.SufiCRM.Features;
using SufiChain.SufiPlatform.SufiCRM.Localization;
using SufiChain.SufiPlatform.SufiCRM.Permissions;
using SufiChain.SufiPlatform.UI.Navigation;

namespace SufiChain.SufiPlatform.SufiCRM.Menus;

public class CrmDealMenuContributor : IMenuContributor
{
    public virtual Task ConfigureMenuAsync(MenuConfigurationContext context)
    {
        if (context.Menu.Name != StandardMenus.Main)
        {
            return Task.CompletedTask;
        }

        var l = context.GetLocalizer<CrmResource>();
        var crmMenu = context.Menu.Items.FirstOrDefault(x => x.Name == ContactsMenus.Crm)
            ?? new ApplicationMenuItem(ContactsMenus.Crm, l["Menu:SufiCRM"], icon: "users", order: 41);
        crmMenu.DisplayName = l["Menu:SufiCRM"];
        crmMenu.IsCollapsed = false;
        if (!context.Menu.Items.Contains(crmMenu))
        {
            context.Menu.AddItem(crmMenu);
        }

        crmMenu.AddItem(Item(l, "SufiCRM.Deals", "Menu:SufiCRM:Deals", "/panel/crm/deals", "columns", 2, CrmDealPermissions.Deals.Default));
        crmMenu.AddItem(Item(l, "SufiCRM.Activities", "Menu:SufiCRM:Activities", "/panel/crm/activities", "activity", 3, CrmDealPermissions.Activities.Default));
        crmMenu.AddItem(Item(l, "SufiCRM.Companies", "Menu:SufiCRM:Companies", "/panel/crm/companies", "building", 4, CrmDealPermissions.Companies.Default));
        if (crmMenu.Items.All(item => item.Name != "SufiCRM.NotificationComposer"))
        {
            crmMenu.AddItem(new ApplicationMenuItem(
                "SufiCRM.NotificationComposer",
                l["Menu:SufiCRM:NotificationComposer"],
                "/panel/crm/notifications/compose",
                "send",
                6).RequirePermissions("SufiCom.Admin.Notifications.Send"));
        }

        var administration = context.Menu.GetAdministration();
        var setup = administration.Items.FirstOrDefault(item => item.Name == "SufiCRM.Setup")
            ?? new ApplicationMenuItem("SufiCRM.Setup", l["Menu:SufiCRM"], icon: "users", order: 5)
            {
                IsCollapsed = false
            };
        if (!administration.Items.Contains(setup))
        {
            administration.AddItem(setup);
        }

        setup.AddItem(Item(l, "SufiCRM.Pipelines", "Menu:SufiCRM:Pipelines", "/panel/admin/crm/pipelines", "git-branch", 1, CrmDealPermissions.Pipelines.Default));
        return Task.CompletedTask;
    }

    private static ApplicationMenuItem Item(
        Microsoft.Extensions.Localization.IStringLocalizer l,
        string name,
        string textKey,
        string url,
        string icon,
        int order,
        string permission)
    {
        return new ApplicationMenuItem(name, l[textKey], url, icon, order)
            .RequirePermissions(permission)
            .RequireFeatures(SufiCrmDealFeatures.Enable);
    }
}
