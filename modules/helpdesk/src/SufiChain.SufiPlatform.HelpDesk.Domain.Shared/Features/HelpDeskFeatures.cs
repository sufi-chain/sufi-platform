namespace SufiChain.SufiPlatform.HelpDesk.Features;

/// <summary>
/// HelpDesk edition feature names.
/// </summary>
public static class HelpDeskFeatures
{
    public const string GroupName = "SufiHelpDesk";

    public static class Names
    {
        public const string KnowledgeBase = GroupName + ".KnowledgeBase";

        public const string KnowledgeBaseArticleHooshvare = GroupName + ".KnowledgeBase.ArticleHooshvare";

        public const string KnowledgeBaseStorageLocalOnly = GroupName + ".KnowledgeBase.Storage.LocalOnly";

        public const string KnowledgeBaseStorageGitBacked = GroupName + ".KnowledgeBase.Storage.GitBacked";

        public const string LiveChat = GroupName + ".LiveChat";

        public const string LiveChatAiHandoff = GroupName + ".LiveChat.AiHandoff";

        public const string LiveChatWidget = GroupName + ".LiveChat.Widget";

        /// <summary>Interactive form intake and the visitor language step. A feature flag, not a paid plan.</summary>

        public const string LiveChatInteractiveIntake = GroupName + ".LiveChat.InteractiveIntake";

        public const string Ticketing = GroupName + ".Ticketing";

        public const string TicketingAiSuggestions = GroupName + ".Ticketing.AiSuggestions";

        /// <summary>
        /// Project-configured ticket intake (organization unit, category, form).
        /// Off until a plan turns it on. A project that configures no steps keeps today's flow.
        /// </summary>
        public const string TicketingDynamicIntake = GroupName + ".Ticketing.DynamicIntake";

        /// <summary>
        /// Marks a HelpDesk ticket from Finance invoice events. Off until a plan turns it on.
        /// </summary>
        public const string TicketingInvoicePayment = GroupName + ".Ticketing.InvoicePayment";
    }

    public static class Usage
    {
        public const string MaxProjects = GroupName + ".Usage.MaxProjects";
        public const string MaxTicketsPerMonth = GroupName + ".Usage.MaxTicketsPerMonth";
        public const string MaxAgents = GroupName + ".Usage.MaxAgents";
        public const string MaxKbArticles = GroupName + ".Usage.MaxKbArticles";
        public const string MaxKbStorageMb = GroupName + ".Usage.MaxKbStorageMb";
    }
}

