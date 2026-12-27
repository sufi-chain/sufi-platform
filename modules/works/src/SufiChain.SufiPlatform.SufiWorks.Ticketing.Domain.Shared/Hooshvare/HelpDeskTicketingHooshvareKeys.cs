using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Hooshvare;

public static class HelpDeskAgentReplyHooshvareKeys
{
    public const string Key = PlatformHooshvareKeys.HelpDeskAgentReply;

    public const string LocalizationResourceName = PlatformHooshvareKeys.LocalizationResources.Ticketing;

    public const int EntityVersion = 2;

    public static readonly string[] ShortcutIds = ["SuggestReply", "Friendly", "Formal", "Acknowledge", "Summarize", "DraftReply", "SplitSubtasks"];

    public static class Context
    {
        public const string TicketId = "ticketId";
        public const string ProjectId = "projectId";
        public const string Subject = "subject";
        public const string Description = "description";
        public const string Thread = "thread";
        public const string Instruction = "instruction";
    }
}

public static class HelpDeskBoardHooshvareKeys
{
    public const string Key = PlatformHooshvareKeys.HelpDeskBoard;

    public const string LocalizationResourceName = PlatformHooshvareKeys.LocalizationResources.Ticketing;

    public const int EntityVersion = 1;

    public static readonly string[] ShortcutIds = ["SummarizeBoard", "FindStuck", "SuggestRebalance"];

    public static class Tools
    {
        public const string Summarize = "helpdesk.ticketing.board.summarize";
        public const string FindStuck = "helpdesk.ticketing.board.find_stuck";
        public const string SuggestRebalance = "helpdesk.ticketing.board.suggest_rebalance";
    }

    public static class Context
    {
        public const string ProjectId = "projectId";
        public const string BoardId = "boardId";
    }
}

public static class HelpDeskTicketTriageHooshvareKeys
{
    public const string Key = PlatformHooshvareKeys.HelpDeskTicketTriage;

    public const string LocalizationResourceName = PlatformHooshvareKeys.LocalizationResources.Ticketing;

    public const int EntityVersion = 2;

    public static readonly string[] ShortcutIds = ["Triage", "SuggestPriority", "SuggestQueue", "Escalate", "SuggestAssignee", "SuggestLabels"];

    public static class Context
    {
        public const string TicketId = "ticketId";
        public const string ProjectId = "projectId";
        public const string Subject = "subject";
        public const string Description = "description";
        public const string Thread = "thread";
        public const string Priority = "priority";
    }
}
