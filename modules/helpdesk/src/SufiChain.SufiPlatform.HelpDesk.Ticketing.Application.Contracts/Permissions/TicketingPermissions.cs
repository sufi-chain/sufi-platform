namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Permissions;

public static class TicketingPermissions
{
    public const string GroupName = "SufiHelpDesk.Ticketing";

    public static class Tickets
    {
        public const string Default = GroupName + ".Tickets";
        public const string Create = Default + ".Create";
        public const string Update = Default + ".Update";
       public const string Delete = Default + ".Delete";
        public const string My = Default + ".My";
   }

    public static class Comments
    {
        public const string Default = GroupName + ".Comments";
        public const string Create = Default + ".Create";
        public const string ManageAttachments = Default + ".ManageAttachments";
    }

public const string Assign = GroupName + ".Assign";
public const string ManageAgentPresence = GroupName + ".ManageAgentPresence";
public const string Escalate = GroupName + ".Escalate";
    public const string ManageSla = GroupName + ".ManageSla";
    public const string ManageRouting = GroupName + ".ManageRouting";
    public const string UseAiSuggestions = GroupName + ".UseAiSuggestions";
    public const string ManageNotifications = GroupName + ".ManageNotifications";
    public const string ViewReports = GroupName + ".ViewReports";
    public const string ManageCannedResponses = GroupName + ".ManageCannedResponses";
    public const string ManageWorkflows = GroupName + ".ManageWorkflows";
    public const string ManageBoards = GroupName + ".ManageBoards";
    public const string ManageAutomation = GroupName + ".ManageAutomation";
    public const string ManageIssueTypes = GroupName + ".ManageIssueTypes";
    public const string ManageSprints = GroupName + ".ManageSprints";
    public const string ShareSavedFilters = GroupName + ".ShareSavedFilters";
    public const string LogWork = GroupName + ".LogWork";
    public const string ManageVersions = GroupName + ".ManageVersions";

    public static string[] GetAll()
    {
        return
        [
            Tickets.Default,
            Tickets.Create,
            Tickets.Update,
           Tickets.Delete,
            Tickets.My,
           Comments.Default,
            Comments.Create,
            Comments.ManageAttachments,
          Assign,
          ManageAgentPresence,
          Escalate,
            ManageSla,
            ManageRouting,
            UseAiSuggestions,
            ManageNotifications,
            ViewReports,
            ManageCannedResponses,
            ManageWorkflows,
            ManageBoards,
            ManageAutomation,
            ManageIssueTypes,
            ManageSprints,
            ShareSavedFilters,
            LogWork,
            ManageVersions
        ];
    }
}
