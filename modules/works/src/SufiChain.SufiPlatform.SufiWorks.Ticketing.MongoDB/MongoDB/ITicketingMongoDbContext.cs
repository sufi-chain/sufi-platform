using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Automation;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Agents;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Boards;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Notifications;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.PriorityRules;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Routing;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Sla;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.CustomFields;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Intake;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.IssueTypes;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Boards;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Sprints;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Collaboration;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Versions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Budgets;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Links;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.WorkLogs;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;
using Volo.Abp.Data;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.MongoDB;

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
