namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Permissions;

public static class LiveChatPermissions
{
    public const string GroupName = "SufiHelpDesk.LiveChat";

    public static class Sessions
    {
        public const string Default = GroupName + ".Sessions";
        public const string View = Default + ".View";
        public const string Manage = Default + ".Manage";
        public const string Close = Default + ".Close";
    }

    public static class Handoff
    {
        public const string Default = GroupName + ".Handoff";
        public const string TakeOver = Default + ".TakeOver";
        public const string GiveToAi = Default + ".GiveToAi";
        public const string Transfer = Default + ".Transfer";
    }

    public const string ViewTranscripts = GroupName + ".ViewTranscripts";
    public const string ManageInboxes = GroupName + ".ManageInboxes";
    public const string ManagePresence = GroupName + ".ManagePresence";
    public const string UseAi = GroupName + ".UseAi";
    public const string CreateTicket = GroupName + ".CreateTicket";

    public static string[] GetAll()
    {
        return
        [
            Sessions.Default,
            Sessions.View,
            Sessions.Manage,
            Sessions.Close,
            Handoff.Default,
            Handoff.TakeOver,
            Handoff.GiveToAi,
            Handoff.Transfer,
            ViewTranscripts,
            ManageInboxes,
            ManagePresence,
            UseAi,
            CreateTicket
        ];
    }
}
