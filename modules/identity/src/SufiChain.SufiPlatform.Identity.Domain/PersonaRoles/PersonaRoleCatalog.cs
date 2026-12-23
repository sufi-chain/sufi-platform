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
            "SufiHelpDesk.Projects",
            "SufiHelpDesk.Ticketing.Tickets",
            "SufiHelpDesk.Ticketing.Tickets.Create",
            "SufiHelpDesk.Ticketing.Tickets.Update",
            "SufiHelpDesk.Ticketing.Tickets.My",
            "SufiHelpDesk.Ticketing.Comments",
            "SufiHelpDesk.Ticketing.Comments.Create",
            "SufiHelpDesk.Ticketing.Comments.ManageAttachments",
            "SufiHelpDesk.Ticketing.Assign",
            "SufiHelpDesk.Ticketing.Escalate",
            "SufiHelpDesk.Ticketing.ManageCannedResponses",
            "SufiHelpDesk.Ticketing.UseAiSuggestions",
            "SufiHelpDesk.KnowledgeBase.Articles",
            "SufiHelpDesk.LiveChat.Sessions",
            "SufiHelpDesk.LiveChat.Sessions.View",
            "Chat.Inbox.Reply",
            "SufiHelpDesk.LiveChat.Sessions.Close",
            "SufiHelpDesk.LiveChat.Handoff",
            "SufiHelpDesk.LiveChat.Handoff.TakeOver",
            "SufiHelpDesk.LiveChat.Handoff.GiveToAi",
            "SufiHelpDesk.LiveChat.Handoff.Transfer",
            "SufiHelpDesk.LiveChat.CreateTicket",
            "SufiHelpDesk.LiveChat.ManagePresence",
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
            "SufiHelpDesk.Projects",
            "SufiHelpDesk.Ticketing.Tickets",
            "SufiHelpDesk.Ticketing.Tickets.Update",
            "SufiHelpDesk.Ticketing.Tickets.My",
            "SufiHelpDesk.Ticketing.Comments",
            "SufiHelpDesk.Ticketing.Comments.Create",
            "SufiHelpDesk.Ticketing.Comments.ManageAttachments",
            "SufiHelpDesk.Ticketing.LogWork",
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
            "SufiHelpDesk.Projects",
            "SufiHelpDesk.Ticketing.Tickets",
            "SufiHelpDesk.Ticketing.Tickets.Update",
            "SufiHelpDesk.Ticketing.Comments",
            "SufiHelpDesk.Ticketing.Comments.Create",
            "SufiHelpDesk.Ticketing.Assign",
            "SufiHelpDesk.Ticketing.ManageCannedResponses",
            "SufiHelpDesk.Ticketing.ViewReports",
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
            "SufiHelpDesk.Ticketing.Tickets.Create",
            "SufiHelpDesk.KnowledgeBase.Articles",
            "SufiHelpDesk.KnowledgeBase.Articles.Create",
            "SufiHelpDesk.KnowledgeBase.Articles.Edit",
            "SufiHelpDesk.KnowledgeBase.Articles.Publish",
            "SufiCRM.Contacts.Create",
            "SufiCRM.Contacts.Edit",
            "SufiCRM.Companies",
            "SufiCRM.Companies.Create",
            "SufiCRM.Companies.Edit"
        ],
        ["contractor.office-manager"] =
        [
            "SufiHelpDesk.Projects",
            "SufiHelpDesk.Budgets",
            "SufiHelpDesk.Ticketing.Tickets",
            "SufiHelpDesk.Ticketing.Tickets.Create",
            "SufiHelpDesk.Ticketing.Tickets.Update",
            "SufiHelpDesk.Ticketing.Comments",
            "SufiHelpDesk.Ticketing.Comments.Create",
            "SufiHelpDesk.Ticketing.Comments.ManageAttachments",
            "SufiHelpDesk.Ticketing.Assign",
            "SufiHelpDesk.Ticketing.ManageCannedResponses",
            "SufiHelpDesk.Ticketing.ViewReports",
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
            "SufiHelpDesk.Projects",
            "SufiHelpDesk.Ticketing.Tickets",
            "SufiHelpDesk.Ticketing.Tickets.Update",
            "SufiHelpDesk.Ticketing.Tickets.My",
            "SufiHelpDesk.Ticketing.Comments",
            "SufiHelpDesk.Ticketing.Comments.Create",
            "SufiHelpDesk.Ticketing.Comments.ManageAttachments",
            "SufiHelpDesk.Ticketing.LogWork",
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
            "SufiHelpDesk.Projects",
            "SufiHelpDesk.Ticketing.Tickets",
            "SufiHelpDesk.Ticketing.Tickets.Create",
            "SufiHelpDesk.Ticketing.Tickets.Update",
            "SufiHelpDesk.Ticketing.Tickets.My",
            "SufiHelpDesk.Ticketing.Comments",
            "SufiHelpDesk.Ticketing.Comments.Create",
            "SufiHelpDesk.Ticketing.Comments.ManageAttachments",
            "SufiHelpDesk.Ticketing.Assign",
            "SufiHelpDesk.Ticketing.Escalate",
            "SufiHelpDesk.Ticketing.ManageCannedResponses",
            "SufiHelpDesk.Ticketing.UseAiSuggestions",
            "SufiHelpDesk.KnowledgeBase.Articles",
            "SufiHelpDesk.LiveChat.Sessions",
            "SufiHelpDesk.LiveChat.Sessions.View",
            "Chat.Inbox.Reply",
            "SufiHelpDesk.LiveChat.Sessions.Close",
            "SufiHelpDesk.LiveChat.Handoff",
            "SufiHelpDesk.LiveChat.Handoff.TakeOver",
            "SufiHelpDesk.LiveChat.Handoff.GiveToAi",
            "SufiHelpDesk.LiveChat.Handoff.Transfer",
            "SufiHelpDesk.LiveChat.CreateTicket",
            "SufiHelpDesk.LiveChat.ManagePresence",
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
            "SufiHelpDesk.Projects",
            "SufiHelpDesk.Ticketing.Tickets",
            "SufiHelpDesk.Ticketing.Tickets.Update",
            "SufiHelpDesk.Ticketing.Tickets.My",
            "SufiHelpDesk.Ticketing.Comments",
            "SufiHelpDesk.Ticketing.Comments.Create",
            "SufiHelpDesk.Ticketing.Comments.ManageAttachments",
            "SufiHelpDesk.Ticketing.LogWork",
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
            "SufiHelpDesk.Projects",
            "SufiHelpDesk.Ticketing.Tickets",
            "SufiHelpDesk.Ticketing.Tickets.Create",
            "SufiHelpDesk.Ticketing.Comments",
            "SufiHelpDesk.Ticketing.Comments.Create",
            "SufiHelpDesk.LiveChat.Sessions",
            "SufiHelpDesk.LiveChat.Sessions.View",
            "Chat.Inbox.Reply",
            "SufiHelpDesk.LiveChat.Sessions.Close",
            "SufiHelpDesk.LiveChat.Handoff",
            "SufiHelpDesk.LiveChat.Handoff.TakeOver",
            "SufiHelpDesk.LiveChat.Handoff.GiveToAi",
            "SufiHelpDesk.LiveChat.Handoff.Transfer",
            "SufiHelpDesk.LiveChat.CreateTicket",
            "SufiHelpDesk.LiveChat.ManagePresence"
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
            "SufiHelpDesk.Projects",
            "SufiHelpDesk.Ticketing.Tickets",
            "SufiHelpDesk.Ticketing.Tickets.Create",
            "SufiHelpDesk.Ticketing.Comments",
            "SufiHelpDesk.Ticketing.Comments.Create"
        ],
        ["propertymanager.maintenance-coordinator"] =
        [
            "SufiHelpDesk.Projects",
            "SufiHelpDesk.Budgets",
            "SufiHelpDesk.KnowledgeBase.Articles",
            "SufiHelpDesk.Ticketing.Tickets",
            "SufiHelpDesk.Ticketing.Tickets.Create",
            "SufiHelpDesk.Ticketing.Tickets.Update",
            "SufiHelpDesk.Ticketing.Tickets.My",
            "SufiHelpDesk.Ticketing.Comments",
            "SufiHelpDesk.Ticketing.Comments.Create",
            "SufiHelpDesk.Ticketing.Comments.ManageAttachments",
            "SufiHelpDesk.Ticketing.Assign",
            "SufiHelpDesk.Ticketing.Escalate",
            "SufiHelpDesk.Ticketing.LogWork",
            "SufiHelpDesk.Ticketing.ManageCannedResponses",
            "SufiCRM.Contacts",
            "SufiCRM.Companies",
            "SufiForms.Forms",
            "SufiForms.Records",
            "SufiForms.Records.Create",
            "SufiForms.Records.Edit"
        ],
        ["clinic.receptionist"] =
        [
            "SufiHelpDesk.Projects",
            "SufiHelpDesk.Ticketing.Tickets",
            "SufiHelpDesk.Ticketing.Tickets.Create",
            "SufiHelpDesk.Ticketing.Tickets.Update",
            "SufiHelpDesk.Ticketing.Tickets.My",
            "SufiHelpDesk.Ticketing.Comments",
            "SufiHelpDesk.Ticketing.Comments.Create",
            "SufiHelpDesk.Ticketing.Comments.ManageAttachments",
            "SufiHelpDesk.Ticketing.ManageCannedResponses",
            "SufiHelpDesk.LiveChat.Sessions",
            "SufiHelpDesk.LiveChat.Sessions.View",
            "Chat.Inbox.Reply",
            "SufiHelpDesk.LiveChat.Sessions.Close",
            "SufiHelpDesk.LiveChat.Handoff",
            "SufiHelpDesk.LiveChat.Handoff.TakeOver",
            "SufiHelpDesk.LiveChat.Handoff.GiveToAi",
            "SufiHelpDesk.LiveChat.Handoff.Transfer",
            "SufiHelpDesk.LiveChat.CreateTicket",
            "SufiHelpDesk.LiveChat.ManagePresence",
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
            "SufiHelpDesk.Projects",
            "SufiHelpDesk.Ticketing.Tickets",
            "SufiHelpDesk.Ticketing.Tickets.Create",
            "SufiHelpDesk.Ticketing.Tickets.Update",
            "SufiHelpDesk.Ticketing.Comments",
            "SufiHelpDesk.Ticketing.Comments.Create",
            "SufiHelpDesk.Ticketing.ManageCannedResponses",
            "SufiHelpDesk.Ticketing.ViewReports",
            "SufiHelpDesk.KnowledgeBase.Articles",
            "SufiHelpDesk.KnowledgeBase.Articles.Create",
            "SufiHelpDesk.KnowledgeBase.Articles.Edit",
            "SufiHelpDesk.KnowledgeBase.Articles.Publish",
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
            "SufiHelpDesk.Projects",
            "SufiHelpDesk.Ticketing.Tickets",
            "SufiHelpDesk.Ticketing.Tickets.Create",
            "SufiHelpDesk.Ticketing.Tickets.Update",
            "SufiHelpDesk.Ticketing.Comments",
            "SufiHelpDesk.Ticketing.Comments.Create",
            "SufiHelpDesk.Ticketing.ViewReports",
            "SufiForms.Forms",
            "SufiForms.Records",
            "SufiForms.Records.Create"
        ],
        ["agency.project-coordinator"] =
        [
            "SufiHelpDesk.Projects",
            "SufiHelpDesk.Projects.Create",
            "SufiHelpDesk.Projects.Edit",
            "SufiHelpDesk.Budgets",
            "SufiHelpDesk.KnowledgeBase.Articles",
            "SufiHelpDesk.KnowledgeBase.Articles.Create",
            "SufiHelpDesk.KnowledgeBase.Articles.Edit",
            "SufiHelpDesk.KnowledgeBase.Articles.Publish",
            "SufiHelpDesk.Ticketing.Tickets",
            "SufiHelpDesk.Ticketing.Tickets.Create",
            "SufiHelpDesk.Ticketing.Tickets.Update",
            "SufiHelpDesk.Ticketing.Tickets.My",
            "SufiHelpDesk.Ticketing.Comments",
            "SufiHelpDesk.Ticketing.Comments.Create",
            "SufiHelpDesk.Ticketing.Comments.ManageAttachments",
            "SufiHelpDesk.Ticketing.Assign",
            "SufiHelpDesk.Ticketing.Escalate",
            "SufiHelpDesk.Ticketing.LogWork",
            "SufiHelpDesk.Ticketing.ManageCannedResponses",
            "SufiHelpDesk.Ticketing.ManageBoards",
            "SufiHelpDesk.Ticketing.ManageIssueTypes",
            "SufiHelpDesk.Ticketing.ManageSprints",
            "SufiHelpDesk.Ticketing.ManageWorkflows",
            "SufiHelpDesk.Ticketing.ManageAutomation",
            "SufiHelpDesk.Ticketing.ShareSavedFilters",
            "SufiHelpDesk.Ticketing.ViewReports",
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
            "SufiHelpDesk.Projects",
            "SufiHelpDesk.Ticketing.Tickets",
            "SufiHelpDesk.Ticketing.Tickets.Create",
            "SufiHelpDesk.Ticketing.Tickets.Update",
            "SufiHelpDesk.Ticketing.Tickets.My",
            "SufiHelpDesk.Ticketing.Comments",
            "SufiHelpDesk.Ticketing.Comments.Create",
            "SufiHelpDesk.Ticketing.Comments.ManageAttachments",
            "SufiHelpDesk.Ticketing.Escalate",
            "SufiHelpDesk.Ticketing.ManageCannedResponses",
            "SufiHelpDesk.Ticketing.UseAiSuggestions",
            "SufiHelpDesk.LiveChat.Sessions",
            "SufiHelpDesk.LiveChat.Sessions.View",
            "Chat.Inbox.Reply",
            "SufiHelpDesk.LiveChat.Sessions.Close",
            "SufiHelpDesk.LiveChat.Handoff",
            "SufiHelpDesk.LiveChat.Handoff.TakeOver",
            "SufiHelpDesk.LiveChat.Handoff.GiveToAi",
            "SufiHelpDesk.LiveChat.Handoff.Transfer",
            "SufiHelpDesk.LiveChat.CreateTicket",
            "SufiHelpDesk.LiveChat.ManagePresence",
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
            "SufiHelpDesk.Projects",
            "SufiHelpDesk.Ticketing.Tickets",
            "SufiHelpDesk.Ticketing.Tickets.Update",
            "SufiHelpDesk.Ticketing.Comments",
            "SufiHelpDesk.Ticketing.Comments.Create",
            "SufiHelpDesk.Ticketing.Assign",
            "SufiHelpDesk.Ticketing.ManageCannedResponses",
            "SufiHelpDesk.Ticketing.ViewReports",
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
