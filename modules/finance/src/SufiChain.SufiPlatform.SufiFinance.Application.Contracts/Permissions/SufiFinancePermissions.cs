namespace SufiChain.SufiPlatform.SufiFinance.Permissions;

public static class SufiFinancePermissions
{
    public const string GroupName = "SufiFinance";

    public static class Currencies
    {
        public const string Default = GroupName + ".Currencies";
        public const string Create = Default + ".Create";
        public const string Edit = Default + ".Edit";
        public const string ChangeStatus = Default + ".ChangeStatus";
        public const string Delete = Default + ".Delete";
    }

    public static class Settings
    {
        public const string Manage = GroupName + ".Settings";
    }
}
