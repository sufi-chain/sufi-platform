using MongoDB.Driver;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Agents;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Notifications;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.PriorityRules;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Routing;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Sla;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.CustomFields;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Intake;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.IssueTypes;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Sprints;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Collaboration;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Versions;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Budgets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Links;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.WorkLogs;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using Volo.Abp.Data;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.MongoDB;

[ConnectionStringName(HelpDeskTicketingDbProperties.ConnectionStringName)]
public interface ITicketingMongoDbContext : IAbpMongoDbContext
{
    IMongoCollection<Ticket> Tickets { get; }
    IMongoCollection<TicketComment> Comments { get; }
    IMongoCollection<TicketCommentAttachment> CommentAttachments { get; }
    IMongoCollection<TicketEvent> Events { get; }
    IMongoCollection<TicketFinanceEventReceipt> TicketFinanceEventReceipts { get; }
    IMongoCollection<TicketNumberSequence> NumberSequences { get; }
    IMongoCollection<ProjectTicketNumberSequence> ProjectNumberSequences { get; }
    IMongoCollection<SlaPolicy> SlaPolicies { get; }
    IMongoCollection<SlaTarget> SlaTargets { get; }
    IMongoCollection<RoutingRule> RoutingRules { get; }
    IMongoCollection<WorkQueue> WorkQueues { get; }
    IMongoCollection<PriorityRule> PriorityRules { get; }
    IMongoCollection<AgentStatus> AgentStatuses { get; }
    IMongoCollection<AgentCapacity> AgentCapacities { get; }
    IMongoCollection<NotificationPreference> NotificationPreferences { get; }
    IMongoCollection<TicketIntakeProfile> IntakeProfiles { get; }
    IMongoCollection<TicketIntakeCategory> IntakeCategories { get; }
    IMongoCollection<TicketIntakeFormBinding> IntakeFormBindings { get; }
    IMongoCollection<TicketIntakeDraft> IntakeDrafts { get; }
    IMongoCollection<TicketWorkflow> TicketWorkflows { get; }
    IMongoCollection<TicketStatusHistory> TicketStatusHistory { get; }
    IMongoCollection<ProjectBudget> ProjectBudgets { get; }
    IMongoCollection<BudgetWorkLogBlockSetting> BudgetWorkLogBlockSettings { get; }
    IMongoCollection<RoleHourlyCostRate> RoleHourlyCostRates { get; }
    IMongoCollection<PersonHourlyCostRate> PersonHourlyCostRates { get; }
    IMongoCollection<BudgetManualCostLine> BudgetManualCostLines { get; }
    IMongoCollection<TicketAutomationRule> TicketAutomationRules { get; }
    IMongoCollection<TicketAutomationRuleRun> TicketAutomationRuleRuns { get; }
    IMongoCollection<TicketIssueType> TicketIssueTypes { get; }
    IMongoCollection<TicketCustomFieldIndex> TicketCustomFieldIndexes { get; }
    IMongoCollection<TicketBoard> TicketBoards { get; }
    IMongoCollection<TicketSprint> TicketSprints { get; }
    IMongoCollection<TicketSprintScopeChange> TicketSprintScopeChanges { get; }
    IMongoCollection<TicketSavedFilter> TicketSavedFilters { get; }
    IMongoCollection<TicketWatcher> TicketWatchers { get; }
    IMongoCollection<TicketWorkLog> TicketWorkLogs { get; }
    IMongoCollection<TicketVersion> TicketVersions { get; }
    IMongoCollection<TicketComponent> TicketComponents { get; }
    IMongoCollection<TicketFixVersion> TicketFixVersions { get; }
    IMongoCollection<TicketComponentLink> TicketComponentLinks { get; }
    IMongoCollection<TicketBoardCardLayout> TicketBoardCardLayouts { get; }
    IMongoCollection<TicketIssueLinkType> TicketIssueLinkTypes { get; }
    IMongoCollection<TicketIssueLink> TicketIssueLinks { get; }
}
