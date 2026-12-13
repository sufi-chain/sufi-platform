namespace SufiChain.SufiPlatform.SufiForms.Permissions;

/// <summary>
/// Permission constant strings for the SufiForms module.
/// </summary>
public static class SufiFormsPermissions
{
    public const string GroupName = "SufiForms";

    public static class Forms
    {
        public const string Default = GroupName + ".Forms";
        public const string Create = Default + ".Create";
        public const string Edit = Default + ".Edit";
        public const string Delete = Default + ".Delete";
        public const string Publish = Default + ".Publish";
    }

    public static class Settings
    {
        public const string Manage = GroupName + ".Settings";
    }

    public static class Records
    {
        public const string Default = GroupName + ".Records";
        public const string Create = Default + ".Create";
        public const string Edit = Default + ".Edit";
        public const string Delete = Default + ".Delete";
        public const string Export = Default + ".Export";
        public const string Import = Default + ".Import";
    }

    public static string[] GetAll() =>
    [
        Forms.Default, Forms.Create, Forms.Edit, Forms.Delete, Forms.Publish,
        Records.Default, Records.Create, Records.Edit, Records.Delete,
        Records.Export, Records.Import,
        Settings.Manage
    ];
}
