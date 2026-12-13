using SufiChain.SufiPlatform.SufiCRM.Contacts.Localization;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Permissions;
using SufiChain.SufiPlatform.UI.Navigation;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Menus;

public class ContactsMenuContributor : IMenuContributor
{
    public virtual Task ConfigureMenuAsync(MenuConfigurationContext context)
    {
        if (context.Menu.Name != StandardMenus.Main)
        {
            return Task.CompletedTask;
        }

        var l = context.GetLocalizer<ContactsResource>();

        var crmMenu = context.Menu.Items.FirstOrDefault(x => x.Name == ContactsMenus.Crm)
            ?? new ApplicationMenuItem(
                ContactsMenus.Crm,
                l["Menu:SufiCRM"],
                icon: "users",
                order: 41);

        crmMenu.DisplayName = l["Menu:SufiCRM"];
        crmMenu.IsCollapsed = false;
        if (!context.Menu.Items.Contains(crmMenu))
        {
            context.Menu.AddItem(crmMenu);
        }

        crmMenu.AddItem(new ApplicationMenuItem(
            ContactsMenus.Contacts,
            l["Menu:SufiCRM:Contacts"],
            url: "/panel/crm/contacts",
            icon: "contact",
            order: 1
        ).RequirePermissions(ContactsPermissions.Contacts.Default));

        return Task.CompletedTask;
    }
}

public static class ContactsMenus
{
    public const string Crm = "SufiCRM";
    public const string Contacts = "SufiCRM.Contacts";
}
