namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Permissions;

public static class ContactsPermissions
{
    public const string GroupName = "SufiCRM.Contacts";

    public static class Contacts
    {
        public const string Default = GroupName;
        public const string Create = Default + ".Create";
        public const string Edit = Default + ".Edit";
        public const string Delete = Default + ".Delete";
        public const string SendInvitation = Default + ".SendInvitation";
        public const string Import = Default + ".Import";
    }

    public static string[] GetAll()
    {
        return
        [
            Contacts.Default,
            Contacts.Create,
            Contacts.Edit,
            Contacts.Delete,
            Contacts.SendInvitation,
            Contacts.Import
        ];
    }
}
