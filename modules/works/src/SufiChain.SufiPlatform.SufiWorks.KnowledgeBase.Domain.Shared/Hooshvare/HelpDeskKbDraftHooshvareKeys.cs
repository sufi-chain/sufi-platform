using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Hooshvare;

public static class HelpDeskKbDraftHooshvareKeys
{
    public const string Key = PlatformHooshvareKeys.HelpDeskKbDraft;

    public const string LocalizationResourceName = PlatformHooshvareKeys.LocalizationResources.KnowledgeBase;

    public const int EntityVersion = 1;

    public static readonly string[] ShortcutIds = ["DraftFromTicket", "Expand", "Summarize", "Translate"];

    public static class Context
    {
        public const string ProjectId = "projectId";
        public const string TicketId = "ticketId";
        public const string Subject = "subject";
        public const string Description = "description";
        public const string Thread = "thread";
    }
}
