using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// Every <see cref="PlatformHooshvareKeys"/> constant is owned by one agent or excluded with a reason.
/// Identities match the current seed source module and kind.
/// </summary>
public static class PlatformHooshvareOwnership
{
    public static readonly IReadOnlyDictionary<string, string> Exclusions =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [PlatformHooshvareKeys.HooshvareCoach] = "Internal coach, hidden from the admin catalog.",
            [PlatformHooshvareKeys.HelpDeskOperatorAssist] = "Retired and hidden from the admin catalog."
        };

    public static readonly IReadOnlyList<AgentCatalogHooshvare> Seeded =
    [
        Identity(PlatformHooshvareKeys.CalendarAssistant, "Calendar", HooshvareKind.Copilot),
        Identity(PlatformHooshvareKeys.ChatOperatorReply, "SufiCom.Chat", HooshvareKind.Copilot),
        Identity(PlatformHooshvareKeys.ChatPublicAssistant, "SufiCom.Chat", HooshvareKind.Assistant),
        Identity(PlatformHooshvareKeys.ChatHomeAgent, "SufiCom.Chat", HooshvareKind.Agent),
        Identity(PlatformHooshvareKeys.CrmOnboarding, "SufiCRM.Contacts", HooshvareKind.Copilot),
        Identity(PlatformHooshvareKeys.HelpDeskKbArticleEditor, "HelpDesk.KnowledgeBase", HooshvareKind.Copilot),
        Identity(PlatformHooshvareKeys.HelpDeskAgentReply, "HelpDesk.Ticketing", HooshvareKind.Copilot),
        Identity(PlatformHooshvareKeys.HelpDeskTicketTriage, "HelpDesk.Ticketing", HooshvareKind.Assistant),
        Identity(PlatformHooshvareKeys.HelpDeskBoard, "HelpDesk.Ticketing", HooshvareKind.Assistant),
        Identity(PlatformHooshvareKeys.HelpDeskKbDraft, "HelpDesk.KnowledgeBase", HooshvareKind.Copilot),
        Identity(PlatformHooshvareKeys.HelpDeskVisitorSupport, "HelpDesk.LiveChat", HooshvareKind.Copilot),
        Identity(PlatformHooshvareKeys.SufiFormsRecordAnalyst, "SufiForms", HooshvareKind.Assistant),
        Identity(PlatformHooshvareKeys.SufiFormsRecordAssistant, "SufiForms", HooshvareKind.Copilot),
        Identity(PlatformHooshvareKeys.SufiFormsFormCreator, "SufiForms", HooshvareKind.Copilot),
        Identity(PlatformHooshvareKeys.SufiComTemplateEditor, "SufiCom", HooshvareKind.Copilot),
        Identity(PlatformHooshvareKeys.CMSSiteBuilder, "SufiCMS", HooshvareKind.Copilot),
        Identity(PlatformHooshvareKeys.CMSWriter, "SufiCMS", HooshvareKind.Copilot),
        Identity(PlatformHooshvareKeys.CMSSiteOps, "SufiCMS", HooshvareKind.Copilot),
        Identity(PlatformHooshvareKeys.WorkspaceReadiness, "SufiAI", HooshvareKind.Assistant),
        Identity(PlatformHooshvareKeys.AuditInvestigator, "AuditLogging", HooshvareKind.Assistant),
        Identity(PlatformHooshvareKeys.JobsInvestigator, "BackgroundJobs", HooshvareKind.Assistant),
        Identity(PlatformHooshvareKeys.LocalizationEditor, "Localization", HooshvareKind.Assistant),
        Identity(PlatformHooshvareKeys.MenusDesigner, "Menus", HooshvareKind.Assistant),
        Identity(PlatformHooshvareKeys.ShortLinksAnalytics, "ShortLinks", HooshvareKind.Assistant),
        Identity(PlatformHooshvareKeys.TagsTaxonomy, "Tags", HooshvareKind.Assistant),
        Identity(PlatformHooshvareKeys.TenantsDiagnostics, "Tenants", HooshvareKind.Assistant),
        Identity(PlatformHooshvareKeys.IdentityAdminAdvisor, "Identity", HooshvareKind.Assistant),
        Identity(PlatformHooshvareKeys.FinancePaymentOps, "SufiFinance.Payments", HooshvareKind.Assistant),
        Identity(PlatformHooshvareKeys.FinanceWalletOps, "SufiFinance.Wallets", HooshvareKind.Assistant),
        Identity(PlatformHooshvareKeys.FinanceInvoiceOps, "SufiFinance.Invoicing", HooshvareKind.Assistant),
        Identity(PlatformHooshvareKeys.SaasDiagnostics, "SufiSaas", HooshvareKind.Assistant)
    ];

    private static AgentCatalogHooshvare Identity(string key, string sourceModule, HooshvareKind kind)
    {
        return new AgentCatalogHooshvare
        {
            Key = key,
            SourceModule = sourceModule,
            Kind = kind,
            IsEnabled = true
        };
    }
}
