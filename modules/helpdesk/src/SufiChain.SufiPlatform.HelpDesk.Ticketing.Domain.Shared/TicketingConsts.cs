using System;
using SufiChain.SufiPlatform.HelpDesk;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing;

public static class TicketingConsts
{
    public const string ModuleName = "SufiHelpDeskTicketing";

    /// <summary>
    /// Logical inbox notification source stamp used by the notification publisher.
    /// </summary>
    public const string NotificationSource = "SufiHelpDesk.Ticketing";

    public const string NotificationTicketIdKey = "TicketId";
    public const string NotificationTicketNumberKey = "TicketNumber";
    public const string NotificationPortalUrlKey = "PortalUrl";

    public const string AdminTicketDetailUrlFormat = "/panel/helpdesk/tickets/{0}";
    public const string PortalTicketDetailUrlFormat = "/panel/portal/helpdesk/my-tickets/{0}";

    public const string DefaultTicketNumberPrefix = "HD-";
    public const int DefaultTicketNumberSequenceStart = 1;
    public const int DefaultMaxCommentAttachmentCount = 10;

    public const int MaxSubjectLength = 256;
    public const int MaxDescriptionLength = 4096;
    public const int MaxTicketNumberLength = 64;
    public const int MaxCommentBodyLength = 4096;
    public const int MaxAttachmentFileNameLength = 256;
    public const int MaxAttachmentMimeTypeLength = 128;
    public const int MaxPriorityRuleNameLength = 128;
    public const int MaxPriorityKeywordLength = 128;
    public const int MaxRoutingRuleNameLength = 128;
    public const int MaxWorkQueueNameLength = 128;
    public const int MaxSlaPolicyNameLength = 128;
    public const int MaxWorkflowNameLength = 128;
    public const int MaxWorkflowStatusKeyLength = 64;
    public const int MaxWorkflowTransitionNameLength = 128;
    public const int MaxSavedFilterNameLength = 128;
    public const int MaxSavedFilterQueryLength = 4000;
    public const int MaxSavedFilterKeywordLength = 256;
    public const int MaxBulkEditCount = 100;
    public const string TransitionScreenSourceModule = "helpdesk.ticket";
    public const string TicketLabelScope = "helpdesk.ticket";
    public const string TicketLabelEntityType = "helpdesk.ticket";
    public const int MaxWorkflowColorLength = 32;
    public const int MaxWorkflowLocalizationKeyLength = 128;
    public const int MaxCardLayoutNameLength = 128;
    public const int MaxCardFieldKeyLength = 128;
    public const int MaxAutomationRuleNameLength = 128;
    public const int MaxAutomationRuleDescriptionLength = 512;
    public const int MaxAutomationMatchValueLength = 256;
    public const int MaxAutomationNotifyMessageLength = 1024;
    public const int MaxAutomationConditions = 8;
    public const int MaxAutomationActions = 8;
    public const int MaxIssueTypeKeyLength = 64;
    public const int MaxIssueTypeNameLength = 128;
    public const int MaxIssueTypeIconLength = 64;
    public const int MaxIssueTypeDescriptionLength = 512;
    public const int MaxCustomFieldKeyLength = 128;
    public const int MaxCustomFieldTextLength = 1024;
    public const int MaxIssueHierarchyDepth = 32;
    public const string CustomFieldSourceModule = "helpdesk.ticket";
    public const int MaxBoardQueryLength = 4000;
    public const int MaxBoardRankLength = 64;
    public const int MaxSprintNameLength = 128;
    public const int MaxSprintGoalLength = 1024;
    public const decimal MaxStoryPoints = 9999m;
    public const int MaxOriginalEstimateMinutes = 6000000;
    public const int MaxNotificationEventNameLength = 64;
    public const int MaxIntakeCategoryNameLength = 128;
    public const int MaxIntakeVisitorIdLength = 64;
    public const int MaxIntakeSelectedOrganizationUnitsLength = 4000;
    public const int MaxIntakeAnswersJsonLength = 32000;
    public const int MaxManualCostDescriptionLength = 512;

    public const string BudgetReportUrlFormat = "/panel/helpdesk/budgets/{0}";
    public const string EpicBudgetReportUrlFormat = "/panel/helpdesk/budgets/{0}?epic={1}";
    public const int MaxVersionNameLength = 128;
    public const int MaxVersionDescriptionLength = 1024;
    public const int MaxComponentNameLength = 128;
    public const int MaxIssueLinkTypeKeyLength = 64;
    public const int MaxIssueLinkTypeNameLength = 128;
    public const int MaxComponentDescriptionLength = 1024;
    public const int MaxWorkLogNoteLength = 1024;
    public const int MaxWorkLogMinutes = 100000;
    public const int MaxReportRangeDays = 366;

    /// <summary>Platform Calendar admin route. Version dates link here as read-only events.</summary>
    public const string CalendarModuleUrl = "/panel/admin/calendar";

    /// <summary>Source type reserved for a later Calendar sync of version release dates.</summary>
    public const string VersionCalendarSourceType = "helpdesk.ticket-version";

    public const string TicketCommentAttachmentStructureKey = HelpDeskConsts.TicketAttachmentStructureKey;
    public const string TicketCommentAttachmentFolderPath = HelpDeskConsts.TicketAttachmentFolderPath;
    public const string TicketCommentAttachmentEntityType = HelpDeskConsts.TicketCommentAttachmentEntityType;
    public const string ProjectAttachmentEntityType = HelpDeskConsts.ProjectAttachmentEntityType;

    public const int DefaultAgentCapacity = 10;
    public const int AgentHeartbeatTimeoutSeconds = 90;

    public static string BuildAdminTicketDetailUrl(Guid ticketId)
        => string.Format(System.Globalization.CultureInfo.InvariantCulture, AdminTicketDetailUrlFormat, ticketId);

    public static string BuildPortalTicketDetailUrl(Guid ticketId)
        => string.Format(System.Globalization.CultureInfo.InvariantCulture, PortalTicketDetailUrlFormat, ticketId);

    public static string BuildBudgetReportUrl(Guid projectId, Guid? epicTicketId) =>
        epicTicketId is { } epic && epic != Guid.Empty
            ? string.Format(System.Globalization.CultureInfo.InvariantCulture, EpicBudgetReportUrlFormat, projectId, epic)
            : string.Format(System.Globalization.CultureInfo.InvariantCulture, BudgetReportUrlFormat, projectId);
}
