using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Agents;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Notifications;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.PriorityRules;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Routing;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Sla;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Intake;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.CustomFields;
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
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore;

[ConnectionStringName(HelpDeskTicketingDbProperties.ConnectionStringName)]
public interface ITicketingDbContext : IEfCoreDbContext
{
    DbSet<Ticket> Tickets { get; }
    DbSet<TicketComment> TicketComments { get; }
    DbSet<TicketCommentAttachment> TicketCommentAttachments { get; }
    DbSet<TicketEvent> TicketEvents { get; }
    DbSet<TicketFinanceEventReceipt> TicketFinanceEventReceipts { get; }
    DbSet<TicketNumberSequence> TicketNumberSequences { get; }
    DbSet<ProjectTicketNumberSequence> ProjectTicketNumberSequences { get; }
    DbSet<SlaPolicy> SlaPolicies { get; }
    DbSet<SlaTarget> SlaTargets { get; }
    DbSet<RoutingRule> RoutingRules { get; }
    DbSet<WorkQueue> WorkQueues { get; }
    DbSet<PriorityRule> PriorityRules { get; }
    DbSet<AgentStatus> AgentStatuses { get; }
    DbSet<AgentCapacity> AgentCapacities { get; }
    DbSet<NotificationPreference> NotificationPreferences { get; }
    DbSet<TicketIntakeProfile> TicketIntakeProfiles { get; }
    DbSet<TicketIntakeCategory> TicketIntakeCategories { get; }
    DbSet<TicketIntakeFormBinding> TicketIntakeFormBindings { get; }
    DbSet<TicketIntakeDraft> TicketIntakeDrafts { get; }
    DbSet<TicketWorkflow> TicketWorkflows { get; }
    DbSet<TicketWorkflowStatus> TicketWorkflowStatuses { get; }
    DbSet<TicketWorkflowTransition> TicketWorkflowTransitions { get; }
    DbSet<TicketStatusHistory> TicketStatusHistory { get; }
    DbSet<ProjectBudget> ProjectBudgets { get; }
    DbSet<BudgetWorkLogBlockSetting> BudgetWorkLogBlockSettings { get; }
    DbSet<RoleHourlyCostRate> RoleHourlyCostRates { get; }
    DbSet<PersonHourlyCostRate> PersonHourlyCostRates { get; }
    DbSet<BudgetManualCostLine> BudgetManualCostLines { get; }
    DbSet<TicketAutomationRule> TicketAutomationRules { get; }
    DbSet<TicketAutomationCondition> TicketAutomationConditions { get; }
    DbSet<TicketAutomationAction> TicketAutomationActions { get; }
    DbSet<TicketAutomationRuleRun> TicketAutomationRuleRuns { get; }
    DbSet<TicketIssueType> TicketIssueTypes { get; }
    DbSet<TicketCustomFieldIndex> TicketCustomFieldIndexes { get; }
    DbSet<TicketBoard> TicketBoards { get; }
    DbSet<TicketBoardColumn> TicketBoardColumns { get; }
    DbSet<TicketSprint> TicketSprints { get; }
    DbSet<TicketSprintScopeChange> TicketSprintScopeChanges { get; }
    DbSet<TicketSavedFilter> TicketSavedFilters { get; }
    DbSet<TicketWatcher> TicketWatchers { get; }
    DbSet<TicketWorkLog> TicketWorkLogs { get; }
    DbSet<TicketVersion> TicketVersions { get; }
    DbSet<TicketComponent> TicketComponents { get; }
    DbSet<TicketFixVersion> TicketFixVersions { get; }
    DbSet<TicketComponentLink> TicketComponentLinks { get; }
    DbSet<TicketBoardCardLayout> TicketBoardCardLayouts { get; }
    DbSet<TicketBoardCardField> TicketBoardCardFields { get; }
    DbSet<TicketIssueLinkType> TicketIssueLinkTypes { get; }
    DbSet<TicketIssueLink> TicketIssueLinks { get; }
}
