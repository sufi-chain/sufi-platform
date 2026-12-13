using Volo.Abp.Reflection;

namespace SufiChain.SufiPlatform.SufiCom.Permissions;

public static class SufiComPermissions
{
    public const string GroupName = "SufiCom";

    public static class Admin
    {
        public const string Default = GroupName + ".Admin";

        public static class Configuration
        {
            public const string Default = Admin.Default + ".Configuration";
            public const string View = Default + ".View";
            public const string Manage = Default + ".Manage";
            public const string Test = Default + ".Test";
        }

        public static class Logs
        {
            public const string Default = Admin.Default + ".Logs";
            public const string View = Default + ".View";
            public const string ViewDetails = Default + ".ViewDetails";
        }
        
        public static class Templates
        {
            public const string Default = Admin.Default + ".Templates";
            public const string Create = Default + ".Create";
            public const string Edit = Default + ".Edit";
            public const string Delete = Default + ".Delete";
            public const string ManageSystem = Default + ".ManageSystem";
            public const string UseAiHooshvare = Default + ".UseAiHooshvare";
        }

        public static class Notifications
        {
            public const string Default = Admin.Default + ".Notifications";
            public const string View = Default + ".View";
            public const string Send = Default + ".Send";
        }

        public static class Channels
        {
            public const string Default = Admin.Default + ".Channels";
            public const string Create = Default + ".Create";
            public const string Edit = Default + ".Edit";
            public const string Delete = Default + ".Delete";
        }

        public static class Settings
        {
            public const string Manage = Admin.Default + ".Settings";
        }

        public static class TelegramConnections
        {
            public const string Default = Admin.Default + ".TelegramConnections";
            public const string View = Default + ".View";
            public const string Manage = Default + ".Manage";
            public const string Connect = Default + ".Connect";
            public const string Disconnect = Default + ".Disconnect";
        }
    }

    // Tenant-level permissions
    public static class Inbox
    {
        public const string Default = GroupName + ".Inbox";
        public const string Delete = Default + ".Delete";
        public const string ManageAll = Default + ".ManageAll";
    }

    public static class Logs
    {
        public const string Default = GroupName + ".Logs";
        public const string ViewDetails = Default + ".ViewDetails";
    }

    public static string[] GetAll()
    {
        return ReflectionHelper.GetPublicConstantsRecursively(typeof(SufiComPermissions));
    }
}
