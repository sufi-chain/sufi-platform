namespace SufiChain.SufiPlatform.Identity.PersonaRoles;

/// <summary>
/// Static catalog of the core staff roles and the opt-in business pack personas.
/// Pack personas mirror the YAML grants in sufi-chain-kb improvements/2026-12-23-persona-role-seed-proposal.md.
/// Core staff roles are derived from the pack personas as agreed in the persona seed design.
/// </summary>
public static class PersonaRoleCatalog
{
    public const string FrontDeskRoleName = "staff.front-desk";
    public const string FieldRoleName = "staff.field";
    public const string BookkeeperRoleName = "staff.bookkeeper";
    public const string EditorRoleName = "staff.editor";
    public const string SupervisorRoleName = "staff.supervisor";

    public static readonly string[] CoreRoleNames =
    [
        FrontDeskRoleName,
        FieldRoleName,
        BookkeeperRoleName,
        EditorRoleName,
        SupervisorRoleName
    ];

    public static readonly string[] PackNames =
    [
        "contractor",
        "repairshop",
        "propertymanager",
        "clinic",
        "agency",
        "retail"
    ];

    private static readonly Dictionary<string, string[]> PackRoleNames = new(StringComparer.Ordinal)
    {
        ["contractor"] =
        [
            "contractor.office-manager",
            "contractor.site-foreman",
            "contractor.bookkeeper"
        ],
        ["repairshop"] =
        [
            "repairshop.service-advisor",
            "repairshop.technician",
            "repairshop.cashier-bookkeeper"
        ],
        ["propertymanager"] =
        [
            "propertymanager.leasing-agent",
            "propertymanager.rent-administrator",
            "propertymanager.maintenance-coordinator"
        ],
        ["clinic"] =
        [
            "clinic.receptionist",
            "clinic.billing-officer",
            "clinic.practice-manager"
        ],
        ["agency"] =
        [
            "agency.account-manager",
            "agency.project-coordinator",
            "agency.web-editor",
            "agency.finance-clerk"
        ],
        ["retail"] =
        [
            "retail.support-agent",
            "retail.store-manager",
            "retail.content-editor"
        ]
    };

    private static readonly Dictionary<string, string[]> RoleGrants = new(StringComparer.Ordinal)
    {
        ["staff.front-desk"] =
        [
            "SufiWorks.Projects",
            "SufiWorks.Ticketing.Tickets",
            "SufiWorks.Ticketing.Tickets.Create",
            "SufiWorks.Ticketing.Tickets.Update",
            "SufiWorks.Ticketing.Tickets.My",
            "SufiWorks.Ticketing.Comments",
            "SufiWorks.Ticketing.Comments.Create",
            "SufiWorks.Ticketing.Comments.ManageAttachments",
            "SufiWorks.Ticketing.Assign",
            "SufiWorks.Ticketing.Escalate",
            "SufiWorks.Ticketing.ManageCannedResponses",
            "SufiWorks.Ticketing.UseAiSuggestions",
            "SufiWorks.KnowledgeBase.Articles",
            "SufiWorks.LiveChat.Sessions",
            "SufiWorks.LiveChat.Sessions.View",
            "Chat.Inbox.Reply",
            "SufiWorks.LiveChat.Sessions.Close",
            "SufiWorks.LiveChat.Handoff",
            "SufiWorks.LiveChat.Handoff.TakeOver",
            "SufiWorks.LiveChat.Handoff.GiveToAi",
            "SufiWorks.LiveChat.Handoff.Transfer",
            "SufiWorks.LiveChat.CreateTicket",
            "SufiWorks.LiveChat.ManagePresence",
            "SufiCRM.Contacts",
            "SufiCRM.Contacts.Create",
            "SufiCRM.Contacts.Edit",
            "SufiCRM.Companies",
            "SufiCRM.Companies.Create",
            "SufiCRM.Companies.Edit",
            "SufiForms.Forms",
            "SufiForms.Records",
            "SufiForms.Records.Create",
            "SufiForms.Records.Edit",
            "SufiFinance.Invoicing.View",
            "SufiFinance.Invoicing.Create",
            "SufiFinance.Payments"
        ],
        ["staff.field"] =
        [
            "SufiWorks.Projects",
            "SufiWorks.Ticketing.Tickets",
            "SufiWorks.Ticketing.Tickets.Update",
            "SufiWorks.Ticketing.Tickets.My",
            "SufiWorks.Ticketing.Comments",
            "SufiWorks.Ticketing.Comments.Create",
            "SufiWorks.Ticketing.Comments.ManageAttachments",
            "SufiWorks.Ticketing.LogWork",
            "SufiForms.Forms",
            "SufiForms.Records",
            "SufiForms.Records.Create"
        ],
        ["staff.bookkeeper"] =
        [
            "SufiFinance.Currencies",
            "SufiFinance.ExchangeRates.View",
            "SufiFinance.Invoicing.View",
            "SufiFinance.Invoicing.Create",
            "SufiFinance.Invoicing.ManageLifecycle",
            "SufiFinance.Payments",
            "SufiFinance.Payments.Reconcile",
            "SufiFinance.Wallets",
            "SufiFinance.Wallets.ManualCredit",
            "SufiCRM.Contacts",
            "SufiForms.Records",
            "SufiForms.Records.Export"
        ],
        ["staff.editor"] =
        [
            "SufiCMS.Pages",
            "SufiCMS.Pages.Create",
            "SufiCMS.Pages.Edit",
            "SufiCMS.Pages.Publish",
            "SufiCMS.Media",
            "SufiCMS.Media.Upload",
            "SufiCMS.Media.Generate",
            "SufiCMS.Seo",
            "SufiCMS.Analytics",
            "SufiForms.Forms",
            "SufiForms.Forms.Create",
            "SufiForms.Forms.Edit",
            "SufiForms.Forms.Publish",
            "SufiForms.Records",
            "SufiForms.Records.Export",
            "SufiCMS.Pages.Review",
            "SufiCMS.Engagement",
            "SufiCMS.Engagement.Moderate"
        ],
        ["staff.supervisor"] =
        [
            "SufiWorks.Projects",
            "SufiWorks.Ticketing.Tickets",
            "SufiWorks.Ticketing.Tickets.Update",
            "SufiWorks.Ticketing.Comments",
            "SufiWorks.Ticketing.Comments.Create",
            "SufiWorks.Ticketing.Assign",
            "SufiWorks.Ticketing.ManageCannedResponses",
            "SufiWorks.Ticketing.ViewReports",
            "SufiFinance.Currencies",
            "SufiFinance.ExchangeRates.View",
            "SufiFinance.Invoicing.View",
            "SufiFinance.Payments",
            "SufiFinance.Payments.Reconcile",
            "SufiFinance.Payments.Refund",
            "SufiFinance.Wallets",
            "SufiCRM.Contacts",
            "SufiCMS.Pages",
            "SufiForms.Forms",
            "SufiForms.Records",
            "SufiForms.Records.Export",
            "SufiCMS.Pages.Create",
            "SufiCMS.Pages.Edit",
            "SufiCMS.Pages.Publish",
            "SufiCMS.Media",
            "SufiCMS.Media.Upload",
            "SufiCMS.Analytics",
            "SufiCMS.Seo",
            "SufiCMS.Engagement",
            "SufiCMS.Engagement.Moderate",
            "SufiForms.Forms.Create",
            "SufiForms.Forms.Edit",
            "SufiForms.Forms.Publish",
            "SufiWorks.Ticketing.Tickets.Create",
            "SufiWorks.KnowledgeBase.Articles",
            "SufiWorks.KnowledgeBase.Articles.Create",
            "SufiWorks.KnowledgeBase.Articles.Edit",
            "SufiWorks.KnowledgeBase.Articles.Publish",
            "SufiCRM.Contacts.Create",
            "SufiCRM.Contacts.Edit",
            "SufiCRM.Companies",
            "SufiCRM.Companies.Create",
            "SufiCRM.Companies.Edit"
        ],
        ["contractor.office-manager"] =
        [
            "SufiWorks.Projects",
            "SufiWorks.Budgets",
            "SufiWorks.Ticketing.Tickets",
            "SufiWorks.Ticketing.Tickets.Create",
            "SufiWorks.Ticketing.Tickets.Update",
            "SufiWorks.Ticketing.Comments",
            "SufiWorks.Ticketing.Comments.Create",
            "SufiWorks.Ticketing.Comments.ManageAttachments",
            "SufiWorks.Ticketing.Assign",
            "SufiWorks.Ticketing.ManageCannedResponses",
            "SufiWorks.Ticketing.ViewReports",
            "SufiForms.Forms",
            "SufiForms.Forms.Create",
            "SufiForms.Forms.Edit",
            "SufiForms.Forms.Publish",
            "SufiForms.Records",
            "SufiForms.Records.Create",
            "SufiForms.Records.Edit",
            "SufiForms.Records.Export",
            "SufiCRM.Contacts",
            "SufiCRM.Contacts.Create",
            "SufiCRM.Contacts.Edit",
            "SufiCRM.Companies",
            "SufiCRM.Companies.Create",
            "SufiCRM.Companies.Edit",
            "SufiCMS.Pages",
            "SufiCMS.Pages.Create",
            "SufiCMS.Pages.Edit",
            "SufiCMS.Media",
            "SufiCMS.Media.Upload",
            "SufiCMS.Analytics",
            "SufiFinance.Invoicing.View",
            "SufiFinance.Invoicing.Create",
            "SufiFinance.Payments"
        ],
        ["contractor.site-foreman"] =
        [
            "SufiWorks.Projects",
            "SufiWorks.Ticketing.Tickets",
            "SufiWorks.Ticketing.Tickets.Update",
            "SufiWorks.Ticketing.Tickets.My",
            "SufiWorks.Ticketing.Comments",
            "SufiWorks.Ticketing.Comments.Create",
            "SufiWorks.Ticketing.Comments.ManageAttachments",
            "SufiWorks.Ticketing.LogWork",
            "SufiForms.Forms",
            "SufiForms.Records",
            "SufiForms.Records.Create"
        ],
        ["contractor.bookkeeper"] =
        [
            "SufiFinance.Currencies",
            "SufiFinance.Invoicing.View",
            "SufiFinance.Invoicing.Create",
            "SufiFinance.Invoicing.ManageLifecycle",
            "SufiFinance.Payments",
            "SufiFinance.Payments.Reconcile",
            "SufiFinance.ExchangeRates.View",
            "SufiCRM.Contacts",
            "SufiForms.Records",
            "SufiForms.Records.Export"
        ],
        ["repairshop.service-advisor"] =
        [
            "SufiWorks.Projects",
            "SufiWorks.Ticketing.Tickets",
            "SufiWorks.Ticketing.Tickets.Create",
            "SufiWorks.Ticketing.Tickets.Update",
            "SufiWorks.Ticketing.Tickets.My",
            "SufiWorks.Ticketing.Comments",
            "SufiWorks.Ticketing.Comments.Create",
            "SufiWorks.Ticketing.Comments.ManageAttachments",
            "SufiWorks.Ticketing.Assign",
            "SufiWorks.Ticketing.Escalate",
            "SufiWorks.Ticketing.ManageCannedResponses",
            "SufiWorks.Ticketing.UseAiSuggestions",
            "SufiWorks.KnowledgeBase.Articles",
            "SufiWorks.LiveChat.Sessions",
            "SufiWorks.LiveChat.Sessions.View",
            "Chat.Inbox.Reply",
            "SufiWorks.LiveChat.Sessions.Close",
            "SufiWorks.LiveChat.Handoff",
            "SufiWorks.LiveChat.Handoff.TakeOver",
            "SufiWorks.LiveChat.Handoff.GiveToAi",
            "SufiWorks.LiveChat.Handoff.Transfer",
            "SufiWorks.LiveChat.CreateTicket",
            "SufiWorks.LiveChat.ManagePresence",
            "SufiCRM.Contacts",
            "SufiCRM.Contacts.Create",
            "SufiCRM.Contacts.Edit",
            "SufiCRM.Companies",
            "SufiCRM.Companies.Create",
            "SufiCRM.Companies.Edit",
            "SufiForms.Forms",
            "SufiForms.Records",
            "SufiForms.Records.Create",
            "SufiForms.Records.Edit",
            "SufiFinance.Invoicing.View",
            "SufiFinance.Invoicing.Create",
            "SufiFinance.Payments"
        ],
        ["repairshop.technician"] =
        [
            "SufiWorks.Projects",
            "SufiWorks.Ticketing.Tickets",
            "SufiWorks.Ticketing.Tickets.Update",
            "SufiWorks.Ticketing.Tickets.My",
            "SufiWorks.Ticketing.Comments",
            "SufiWorks.Ticketing.Comments.Create",
            "SufiWorks.Ticketing.Comments.ManageAttachments",
            "SufiWorks.Ticketing.LogWork",
            "SufiForms.Forms",
            "SufiForms.Records",
            "SufiForms.Records.Create"
        ],
        ["repairshop.cashier-bookkeeper"] =
        [
            "SufiFinance.Currencies",
            "SufiFinance.ExchangeRates.View",
            "SufiFinance.Invoicing.View",
            "SufiFinance.Invoicing.Create",
            "SufiFinance.Invoicing.ManageLifecycle",
            "SufiFinance.Payments",
            "SufiFinance.Payments.Reconcile",
            "SufiFinance.Wallets",
            "SufiFinance.Wallets.ManualCredit",
            "SufiCRM.Contacts",
            "SufiForms.Records",
            "SufiForms.Records.Export"
        ],
        ["propertymanager.leasing-agent"] =
        [
            "SufiCRM.Contacts",
            "SufiCRM.Contacts.Create",
            "SufiCRM.Contacts.Edit",
            "SufiCRM.Companies",
            "SufiCRM.Companies.Create",
            "SufiCRM.Companies.Edit",
            "SufiCRM.Deals",
            "SufiCRM.Deals.Create",
            "SufiCRM.Deals.Edit",
            "SufiCRM.Pipelines",
            "SufiCRM.Activities",
            "SufiCRM.Activities.Create",
            "SufiCRM.Activities.Edit",
            "SufiCMS.Pages",
            "SufiCMS.Pages.Create",
            "SufiCMS.Pages.Edit",
            "SufiCMS.Media",
            "SufiCMS.Media.Upload",
            "SufiForms.Forms",
            "SufiForms.Records",
            "SufiForms.Records.Create",
            "SufiForms.Records.Edit",
            "SufiWorks.Projects",
            "SufiWorks.Ticketing.Tickets",
            "SufiWorks.Ticketing.Tickets.Create",
            "SufiWorks.Ticketing.Comments",
            "SufiWorks.Ticketing.Comments.Create",
            "SufiWorks.LiveChat.Sessions",
            "SufiWorks.LiveChat.Sessions.View",
            "Chat.Inbox.Reply",
            "SufiWorks.LiveChat.Sessions.Close",
            "SufiWorks.LiveChat.Handoff",
            "SufiWorks.LiveChat.Handoff.TakeOver",
            "SufiWorks.LiveChat.Handoff.GiveToAi",
            "SufiWorks.LiveChat.Handoff.Transfer",
            "SufiWorks.LiveChat.CreateTicket",
            "SufiWorks.LiveChat.ManagePresence"
        ],
        ["propertymanager.rent-administrator"] =
        [
            "SufiFinance.Currencies",
            "SufiFinance.ExchangeRates.View",
            "SufiFinance.Invoicing.View",
            "SufiFinance.Invoicing.Create",
            "SufiFinance.Invoicing.ManageLifecycle",
            "SufiFinance.Payments",
            "SufiFinance.Payments.Reconcile",
            "SufiFinance.Wallets",
            "SufiCRM.Contacts",
            "SufiCRM.Companies",
            "SufiForms.Forms",
            "SufiForms.Records",
            "SufiForms.Records.Export",
            "SufiWorks.Projects",
            "SufiWorks.Ticketing.Tickets",
            "SufiWorks.Ticketing.Tickets.Create",
            "SufiWorks.Ticketing.Comments",
            "SufiWorks.Ticketing.Comments.Create"
        ],
        ["propertymanager.maintenance-coordinator"] =
        [
            "SufiWorks.Projects",
            "SufiWorks.Budgets",
            "SufiWorks.KnowledgeBase.Articles",
            "SufiWorks.Ticketing.Tickets",
            "SufiWorks.Ticketing.Tickets.Create",
            "SufiWorks.Ticketing.Tickets.Update",
            "SufiWorks.Ticketing.Tickets.My",
            "SufiWorks.Ticketing.Comments",
            "SufiWorks.Ticketing.Comments.Create",
            "SufiWorks.Ticketing.Comments.ManageAttachments",
            "SufiWorks.Ticketing.Assign",
            "SufiWorks.Ticketing.Escalate",
            "SufiWorks.Ticketing.LogWork",
            "SufiWorks.Ticketing.ManageCannedResponses",
            "SufiCRM.Contacts",
            "SufiCRM.Companies",
            "SufiForms.Forms",
            "SufiForms.Records",
            "SufiForms.Records.Create",
            "SufiForms.Records.Edit"
        ],
        ["clinic.receptionist"] =
        [
            "SufiWorks.Projects",
            "SufiWorks.Ticketing.Tickets",
            "SufiWorks.Ticketing.Tickets.Create",
            "SufiWorks.Ticketing.Tickets.Update",
            "SufiWorks.Ticketing.Tickets.My",
            "SufiWorks.Ticketing.Comments",
            "SufiWorks.Ticketing.Comments.Create",
            "SufiWorks.Ticketing.Comments.ManageAttachments",
            "SufiWorks.Ticketing.ManageCannedResponses",
            "SufiWorks.LiveChat.Sessions",
            "SufiWorks.LiveChat.Sessions.View",
            "Chat.Inbox.Reply",
            "SufiWorks.LiveChat.Sessions.Close",
            "SufiWorks.LiveChat.Handoff",
            "SufiWorks.LiveChat.Handoff.TakeOver",
            "SufiWorks.LiveChat.Handoff.GiveToAi",
            "SufiWorks.LiveChat.Handoff.Transfer",
            "SufiWorks.LiveChat.CreateTicket",
            "SufiWorks.LiveChat.ManagePresence",
            "SufiCRM.Contacts",
            "SufiCRM.Contacts.Create",
            "SufiCRM.Contacts.Edit",
            "SufiForms.Forms",
            "SufiForms.Records",
            "SufiForms.Records.Create",
            "SufiForms.Records.Edit"
        ],
        ["clinic.billing-officer"] =
        [
            "SufiFinance.Currencies",
            "SufiFinance.ExchangeRates.View",
            "SufiFinance.Invoicing.View",
            "SufiFinance.Invoicing.Create",
            "SufiFinance.Invoicing.ManageLifecycle",
            "SufiFinance.Payments",
            "SufiFinance.Payments.Reconcile",
            "SufiFinance.Wallets",
            "SufiCRM.Contacts",
            "SufiForms.Records",
            "SufiForms.Records.Export"
        ],
        ["clinic.practice-manager"] =
        [
            "SufiCMS.Pages",
            "SufiCMS.Pages.Create",
            "SufiCMS.Pages.Edit",
            "SufiCMS.Pages.Publish",
            "SufiCMS.Media",
            "SufiCMS.Media.Upload",
            "SufiCMS.Analytics",
            "SufiCMS.Seo",
            "SufiCMS.Engagement",
            "SufiCMS.Engagement.Moderate",
            "SufiForms.Forms",
            "SufiForms.Forms.Create",
            "SufiForms.Forms.Edit",
            "SufiForms.Forms.Publish",
            "SufiForms.Records",
            "SufiForms.Records.Export",
            "SufiWorks.Projects",
            "SufiWorks.Ticketing.Tickets",
            "SufiWorks.Ticketing.Tickets.Create",
            "SufiWorks.Ticketing.Tickets.Update",
            "SufiWorks.Ticketing.Comments",
            "SufiWorks.Ticketing.Comments.Create",
            "SufiWorks.Ticketing.ManageCannedResponses",
            "SufiWorks.Ticketing.ViewReports",
            "SufiWorks.KnowledgeBase.Articles",
            "SufiWorks.KnowledgeBase.Articles.Create",
            "SufiWorks.KnowledgeBase.Articles.Edit",
            "SufiWorks.KnowledgeBase.Articles.Publish",
            "SufiCRM.Contacts",
            "SufiCRM.Contacts.Create",
            "SufiCRM.Contacts.Edit",
            "SufiCRM.Companies",
            "SufiCRM.Companies.Create",
            "SufiCRM.Companies.Edit",
            "SufiFinance.Invoicing.View",
            "SufiFinance.Payments"
        ],
        ["agency.account-manager"] =
        [
            "SufiCRM.Contacts",
            "SufiCRM.Contacts.Create",
            "SufiCRM.Contacts.Edit",
            "SufiCRM.Companies",
            "SufiCRM.Companies.Create",
            "SufiCRM.Companies.Edit",
            "SufiCRM.Deals",
            "SufiCRM.Deals.Create",
            "SufiCRM.Deals.Edit",
            "SufiCRM.Pipelines",
            "SufiCRM.Activities",
            "SufiCRM.Activities.Create",
            "SufiCRM.Activities.Edit",
            "SufiFinance.Invoicing.View",
            "SufiFinance.Invoicing.Create",
            "SufiFinance.Payments",
            "SufiWorks.Projects",
            "SufiWorks.Ticketing.Tickets",
            "SufiWorks.Ticketing.Tickets.Create",
            "SufiWorks.Ticketing.Tickets.Update",
            "SufiWorks.Ticketing.Comments",
            "SufiWorks.Ticketing.Comments.Create",
            "SufiWorks.Ticketing.ViewReports",
            "SufiForms.Forms",
            "SufiForms.Records",
            "SufiForms.Records.Create"
        ],
        ["agency.project-coordinator"] =
        [
            "SufiWorks.Projects",
            "SufiWorks.Projects.Create",
            "SufiWorks.Projects.Edit",
            "SufiWorks.Budgets",
            "SufiWorks.KnowledgeBase.Articles",
            "SufiWorks.KnowledgeBase.Articles.Create",
            "SufiWorks.KnowledgeBase.Articles.Edit",
            "SufiWorks.KnowledgeBase.Articles.Publish",
            "SufiWorks.Ticketing.Tickets",
            "SufiWorks.Ticketing.Tickets.Create",
            "SufiWorks.Ticketing.Tickets.Update",
            "SufiWorks.Ticketing.Tickets.My",
            "SufiWorks.Ticketing.Comments",
            "SufiWorks.Ticketing.Comments.Create",
            "SufiWorks.Ticketing.Comments.ManageAttachments",
            "SufiWorks.Ticketing.Assign",
            "SufiWorks.Ticketing.Escalate",
            "SufiWorks.Ticketing.LogWork",
            "SufiWorks.Ticketing.ManageCannedResponses",
            "SufiWorks.Ticketing.ManageBoards",
            "SufiWorks.Ticketing.ManageIssueTypes",
            "SufiWorks.Ticketing.ManageSprints",
            "SufiWorks.Ticketing.ManageWorkflows",
            "SufiWorks.Ticketing.ManageAutomation",
            "SufiWorks.Ticketing.ShareSavedFilters",
            "SufiWorks.Ticketing.ViewReports",
            "SufiForms.Forms",
            "SufiForms.Records",
            "SufiForms.Records.Create",
            "SufiForms.Records.Export"
        ],
        ["agency.web-editor"] =
        [
            "SufiCMS.Pages",
            "SufiCMS.Pages.Create",
            "SufiCMS.Pages.Edit",
            "SufiCMS.Pages.Publish",
            "SufiCMS.Pages.Review",
            "SufiCMS.Media",
            "SufiCMS.Media.Upload",
            "SufiCMS.Seo",
            "SufiCMS.Analytics",
            "SufiCMS.Engagement",
            "SufiCMS.Engagement.Moderate",
            "SufiForms.Forms",
            "SufiForms.Records"
        ],
        ["agency.finance-clerk"] =
        [
            "SufiFinance.Currencies",
            "SufiFinance.ExchangeRates.View",
            "SufiFinance.Invoicing.View",
            "SufiFinance.Invoicing.Create",
            "SufiFinance.Invoicing.ManageLifecycle",
            "SufiFinance.Payments",
            "SufiFinance.Payments.Reconcile",
            "SufiFinance.Wallets",
            "SufiCRM.Contacts",
            "SufiCRM.Companies",
            "SufiForms.Records",
            "SufiForms.Records.Export"
        ],
        ["retail.support-agent"] =
        [
            "SufiWorks.Projects",
            "SufiWorks.Ticketing.Tickets",
            "SufiWorks.Ticketing.Tickets.Create",
            "SufiWorks.Ticketing.Tickets.Update",
            "SufiWorks.Ticketing.Tickets.My",
            "SufiWorks.Ticketing.Comments",
            "SufiWorks.Ticketing.Comments.Create",
            "SufiWorks.Ticketing.Comments.ManageAttachments",
            "SufiWorks.Ticketing.Escalate",
            "SufiWorks.Ticketing.ManageCannedResponses",
            "SufiWorks.Ticketing.UseAiSuggestions",
            "SufiWorks.LiveChat.Sessions",
            "SufiWorks.LiveChat.Sessions.View",
            "Chat.Inbox.Reply",
            "SufiWorks.LiveChat.Sessions.Close",
            "SufiWorks.LiveChat.Handoff",
            "SufiWorks.LiveChat.Handoff.TakeOver",
            "SufiWorks.LiveChat.Handoff.GiveToAi",
            "SufiWorks.LiveChat.Handoff.Transfer",
            "SufiWorks.LiveChat.CreateTicket",
            "SufiWorks.LiveChat.ManagePresence",
            "SufiCRM.Contacts",
            "SufiCRM.Contacts.Create",
            "SufiCRM.Contacts.Edit",
            "SufiForms.Forms",
            "SufiForms.Records",
            "SufiForms.Records.Create",
            "SufiForms.Records.Edit",
            "SufiFinance.Invoicing.View",
            "SufiFinance.Payments"
        ],
        ["retail.store-manager"] =
        [
            "SufiWorks.Projects",
            "SufiWorks.Ticketing.Tickets",
            "SufiWorks.Ticketing.Tickets.Update",
            "SufiWorks.Ticketing.Comments",
            "SufiWorks.Ticketing.Comments.Create",
            "SufiWorks.Ticketing.Assign",
            "SufiWorks.Ticketing.ManageCannedResponses",
            "SufiWorks.Ticketing.ViewReports",
            "SufiFinance.Currencies",
            "SufiFinance.ExchangeRates.View",
            "SufiFinance.Invoicing.View",
            "SufiFinance.Payments",
            "SufiFinance.Payments.Reconcile",
            "SufiFinance.Payments.Refund",
            "SufiFinance.Wallets",
            "SufiCRM.Contacts",
            "SufiCMS.Pages",
            "SufiForms.Forms",
            "SufiForms.Records",
            "SufiForms.Records.Export"
        ],
        ["retail.content-editor"] =
        [
            "SufiCMS.Pages",
            "SufiCMS.Pages.Create",
            "SufiCMS.Pages.Edit",
            "SufiCMS.Pages.Publish",
            "SufiCMS.Media",
            "SufiCMS.Media.Upload",
            "SufiCMS.Media.Generate",
            "SufiCMS.Seo",
            "SufiCMS.Analytics",
            "SufiForms.Forms",
            "SufiForms.Forms.Create",
            "SufiForms.Forms.Edit",
            "SufiForms.Forms.Publish",
            "SufiForms.Records",
            "SufiForms.Records.Export"
        ]
    };

    public static IReadOnlyList<string> GetRoleNames(PersonaSeedSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var roles = new List<string>();
        if (settings.SeedCoreStaffRoles)
        {
            roles.AddRange(CoreRoleNames);
        }

        foreach (var pack in settings.GetSelectedPackNames())
        {
            roles.AddRange(PackRoleNames[pack]);
        }

        return roles;
    }

    public static IReadOnlyList<string> GetPermissions(string roleName)
    {
        if (!RoleGrants.TryGetValue(roleName, out var permissions))
        {
            throw new KeyNotFoundException($"Unknown persona role: {roleName}.");
        }

        return permissions;
    }

    public static IReadOnlyList<string> GetPackRoleNames(string packName)
    {
        if (!PackRoleNames.TryGetValue(packName, out var roles))
        {
            throw new KeyNotFoundException($"Unknown business pack: {packName}.");
        }

        return roles;
    }
}
