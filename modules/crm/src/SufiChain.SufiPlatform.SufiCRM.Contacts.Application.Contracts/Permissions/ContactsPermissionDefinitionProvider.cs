using SufiChain.SufiPlatform.SufiCRM.Contacts.Localization;
using SufiChain.SufiPlatform.Authorization.Permissions;

using Volo.Abp.Localization;
namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Permissions;

public class ContactsPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var group = context.AddGroup(ContactsPermissions.GroupName, L("Permission:SufiCRM.Contacts"));

        var contacts = group.AddPermission(ContactsPermissions.Contacts.Default, L("Permission:SufiCRM.Contacts.Default"));
        contacts.AddChild(ContactsPermissions.Contacts.Create, L("Permission:SufiCRM.Contacts.Create"));
        contacts.AddChild(ContactsPermissions.Contacts.Edit, L("Permission:SufiCRM.Contacts.Edit"));
        contacts.AddChild(ContactsPermissions.Contacts.Delete, L("Permission:SufiCRM.Contacts.Delete"));
        contacts.AddChild(ContactsPermissions.Contacts.SendInvitation, L("Permission:SufiCRM.Contacts.SendInvitation"));
        contacts.AddChild(ContactsPermissions.Contacts.Import, L("Permission:SufiCRM.Contacts.Import"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<ContactsResource>(name);
    }
}
