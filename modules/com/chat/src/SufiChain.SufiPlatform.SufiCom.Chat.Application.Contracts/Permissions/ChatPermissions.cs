namespace SufiChain.SufiPlatform.SufiCom.Chat.Permissions;

public static class ChatPermissions
{
    /// <summary>
    /// Permission management UI group. Nests under <c>SufiCom</c> via dotted naming.
    /// </summary>
    public const string GroupName = "SufiCom.Chat";

    /// <summary>
    /// Stable permission name prefix. Keep unchanged — existing grants use these keys.
    /// </summary>
    public const string NamePrefix = "Chat";

    public static class Sessions
    {
        public const string Default = NamePrefix + ".Sessions";
        public const string Create = Default + ".Create";
        public const string CreateGroup = Default + ".CreateGroup";
        public const string Close = Default + ".Close";
        public const string Manage = Default + ".Manage";
    }

    public static class Messages
    {
        public const string Default = NamePrefix + ".Messages";
        public const string Send = Default + ".Send";
        public const string SendInternal = Default + ".SendInternal";
        public const string Delete = Default + ".Delete";
        public const string ViewInternal = Default + ".ViewInternal";
    }

    public static class Inbox
    {
        public const string Default = NamePrefix + ".Inbox";
        public const string User = Default + ".User";
        public const string Operator = Default + ".Operator";
        public const string Admin = Default + ".Admin";
        public const string Reply = Default + ".Reply";
        public const string Manage = Default + ".Manage";
    }

    public static class Usage
    {
        public const string Default = NamePrefix + ".Usage";
        public const string View = Default + ".View";
        public const string ManagePolicies = Default + ".ManagePolicies";
    }

    public static class AiUsage
    {
        public const string Default = NamePrefix + ".AiUsage";
        public const string View = Default + ".View";
        public const string Manage = Default + ".Manage";
    }

    public static class Settings
    {
        public const string Default = NamePrefix + ".Settings";
        public const string Manage = Default + ".Manage";
        public const string Timeouts = Default + ".Timeouts";
    }

    public static class Links
    {
        public const string Default = NamePrefix + ".Links";
        public const string Manage = Default + ".Manage";
    }
}
