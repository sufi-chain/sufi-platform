namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare
{
    /// <summary>
    /// Canonical platform hooshvare keys and localization resource names.
    /// Each key is owned by the corresponding module <c>*HooshvareKeys</c> class; keep values in sync.
    /// </summary>
    public static class PlatformHooshvareKeys
    {
        public const string CalendarAssistant = "SufiCalendar:Assistant";

        public const string ChatOperatorReply = "SufiComChat:OperatorReply";

        public const string ChatPublicAssistant = "SufiComChat:PublicAssistant";

        public const string ChatHomeAgent = "SufiComChat:HomeAgent";

        public const string CrmOnboarding = "SufiCRM:Onboarding";

        public const string HelpDeskKbArticleEditor = "SufiHelpDesk:ArticleEditor";

        public const string HelpDeskAgentReply = "SufiHelpDesk:AgentReply";

        public const string HelpDeskTicketTriage = "SufiHelpDesk:TicketTriage";

        public const string HelpDeskBoard = "SufiHelpDesk:Board";

        public const string HelpDeskKbDraft = "SufiHelpDesk:KbDraft";

        public const string HelpDeskVisitorSupport = "SufiHelpDesk:VisitorSupport";

        public const string HelpDeskOperatorAssist = "SufiHelpDesk:OperatorAssist";

        public const string SufiFormsRecordAnalyst = "SufiForms:RecordAnalyst";

        public const string SufiFormsRecordAssistant = "SufiForms:RecordAssistant";
        public const string SufiFormsFormCreator = "SufiForms:FormCreator";

        public const string SufiComTemplateEditor = "SufiCom:TemplateEditor";

        public const string CMSSiteBuilder = "SufiCMS:SiteBuilder";

        public const string CMSWriter = "SufiCMS:Writer";

        public const string CMSSiteOps = "SufiCMS:SiteOps";

        public const string WorkspaceReadiness = "SufiAI:WorkspaceReadiness";

        public const string AuditInvestigator = "SufiAudit:Investigator";

        public const string JobsInvestigator = "SufiJobs:Investigator";

        public const string LocalizationEditor = "SufiLocalization:Editor";

        public const string MenusDesigner = "SufiMenus:Designer";

        public const string ShortLinksAnalytics = "SufiShortLinks:Analytics";

        public const string TagsTaxonomy = "SufiTags:Taxonomy";

        public const string TenantsDiagnostics = "SufiTenants:Diagnostics";

        public const string IdentityAdminAdvisor = "SufiIdentity:AdminAdvisor";

        public const string FinancePaymentOps = "SufiFinance:PaymentOps";

        public const string FinanceWalletOps = "SufiFinance:WalletOps";

        public const string FinanceInvoiceOps = "SufiFinance:InvoiceOps";

        public const string SaasDiagnostics = "SufiSaas:Diagnostics";

        public const string HooshvareCoach = "ai.hooshvare.coach";

        /// <summary>
        /// Internal or retired keys that must not appear in catalog or admin definition lists.
        /// </summary>
        public static bool IsHiddenFromAdminCatalog(string? hooshvareKey)
        {
            return hooshvareKey == HooshvareCoach || hooshvareKey == HelpDeskOperatorAssist;
        }

        public static class LocalizationResources
        {
            public const string Calendar = "Calendar";

            public const string Chat = "Chat";

            public const string CrmContacts = "SufiCRMContacts";

            public const string KnowledgeBase = "KnowledgeBase";

            public const string Ticketing = "Ticketing";

            public const string LiveChat = "LiveChat";

            public const string SufiForms = "SufiForms";

            public const string Communications = "SufiCom";

            public const string CMS = "SufiCMS";

            public const string AI = "AI";

            public const string AuditLogging = "SufiAuditLogging";

            public const string BackgroundJobs = "SufiBackgroundJobs";

            public const string Localization = "Localization";

            public const string Menus = "Menus";

            public const string ShortLinks = "SufiShortLinks";

            public const string Tags = "Tags";

            public const string Tenants = "SufiTenants";

            public const string Identity = "SufiIdentity";

            public const string Finance = "SufiFinance";

            public const string Saas = "SufiSaas";
        }

        /// <summary>
        /// Canonical localization resource for a static platform hooshvare key.
        /// Used to heal rows whose <c>LocalizationResourceName</c> was wiped by older Configure saves.
        /// </summary>
        public static string? GetLocalizationResourceNameOrNull(string? hooshvareKey)
        {
            if (string.IsNullOrWhiteSpace(hooshvareKey))
            {
                return null;
            }

            return hooshvareKey switch
            {
                CalendarAssistant => LocalizationResources.Calendar,
                ChatOperatorReply or ChatPublicAssistant or ChatHomeAgent => LocalizationResources.Chat,
                CrmOnboarding => LocalizationResources.CrmContacts,
                HelpDeskAgentReply or HelpDeskTicketTriage or HelpDeskBoard => LocalizationResources.Ticketing,
                HelpDeskKbDraft or HelpDeskKbArticleEditor => LocalizationResources.KnowledgeBase,
                HelpDeskVisitorSupport or HelpDeskOperatorAssist => LocalizationResources.LiveChat,
                SufiFormsRecordAnalyst or SufiFormsRecordAssistant or SufiFormsFormCreator => LocalizationResources.SufiForms,
                SufiComTemplateEditor => LocalizationResources.Communications,
                CMSSiteBuilder or CMSWriter or CMSSiteOps => LocalizationResources.CMS,
                WorkspaceReadiness => LocalizationResources.AI,
                AuditInvestigator => LocalizationResources.AuditLogging,
                JobsInvestigator => LocalizationResources.BackgroundJobs,
                LocalizationEditor => LocalizationResources.Localization,
                MenusDesigner => LocalizationResources.Menus,
                ShortLinksAnalytics => LocalizationResources.ShortLinks,
                TagsTaxonomy => LocalizationResources.Tags,
                TenantsDiagnostics => LocalizationResources.Tenants,
                IdentityAdminAdvisor => LocalizationResources.Identity,
                FinancePaymentOps or FinanceWalletOps or FinanceInvoiceOps => LocalizationResources.Finance,
                SaasDiagnostics => LocalizationResources.Saas,
                _ => null
            };
        }
    }
}
