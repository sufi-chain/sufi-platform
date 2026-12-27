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
public class TicketingMongoDbContext : AbpMongoDbContext, ITicketingMongoDbContext
{
    public IMongoCollection<Ticket> Tickets => Collection<Ticket>();
    public IMongoCollection<TicketComment> Comments => Collection<TicketComment>();
    public IMongoCollection<TicketCommentAttachment> CommentAttachments => Collection<TicketCommentAttachment>();
    public IMongoCollection<TicketEvent> Events => Collection<TicketEvent>();
    public IMongoCollection<TicketFinanceEventReceipt> TicketFinanceEventReceipts => Collection<TicketFinanceEventReceipt>();
    public IMongoCollection<TicketNumberSequence> NumberSequences => Collection<TicketNumberSequence>();
    public IMongoCollection<ProjectTicketNumberSequence> ProjectNumberSequences => Collection<ProjectTicketNumberSequence>();
    public IMongoCollection<SlaPolicy> SlaPolicies => Collection<SlaPolicy>();
    public IMongoCollection<SlaTarget> SlaTargets => Collection<SlaTarget>();
    public IMongoCollection<RoutingRule> RoutingRules => Collection<RoutingRule>();
    public IMongoCollection<WorkQueue> WorkQueues => Collection<WorkQueue>();
    public IMongoCollection<PriorityRule> PriorityRules => Collection<PriorityRule>();
    public IMongoCollection<AgentStatus> AgentStatuses => Collection<AgentStatus>();
    public IMongoCollection<AgentCapacity> AgentCapacities => Collection<AgentCapacity>();
    public IMongoCollection<NotificationPreference> NotificationPreferences => Collection<NotificationPreference>();
    public IMongoCollection<TicketIntakeProfile> IntakeProfiles => Collection<TicketIntakeProfile>();
    public IMongoCollection<TicketIntakeCategory> IntakeCategories => Collection<TicketIntakeCategory>();
    public IMongoCollection<TicketIntakeFormBinding> IntakeFormBindings => Collection<TicketIntakeFormBinding>();
    public IMongoCollection<TicketIntakeDraft> IntakeDrafts => Collection<TicketIntakeDraft>();
    public IMongoCollection<TicketWorkflow> TicketWorkflows => Collection<TicketWorkflow>();
    public IMongoCollection<TicketStatusHistory> TicketStatusHistory => Collection<TicketStatusHistory>();
    public IMongoCollection<ProjectBudget> ProjectBudgets => Collection<ProjectBudget>();
    public IMongoCollection<BudgetWorkLogBlockSetting> BudgetWorkLogBlockSettings => Collection<BudgetWorkLogBlockSetting>();
    public IMongoCollection<RoleHourlyCostRate> RoleHourlyCostRates => Collection<RoleHourlyCostRate>();
    public IMongoCollection<PersonHourlyCostRate> PersonHourlyCostRates => Collection<PersonHourlyCostRate>();
    public IMongoCollection<BudgetManualCostLine> BudgetManualCostLines => Collection<BudgetManualCostLine>();
    public IMongoCollection<TicketAutomationRule> TicketAutomationRules => Collection<TicketAutomationRule>();
    public IMongoCollection<TicketAutomationRuleRun> TicketAutomationRuleRuns => Collection<TicketAutomationRuleRun>();
    public IMongoCollection<TicketIssueType> TicketIssueTypes => Collection<TicketIssueType>();
    public IMongoCollection<TicketCustomFieldIndex> TicketCustomFieldIndexes => Collection<TicketCustomFieldIndex>();
    public IMongoCollection<TicketBoard> TicketBoards => Collection<TicketBoard>();
    public IMongoCollection<TicketSprint> TicketSprints => Collection<TicketSprint>();
    public IMongoCollection<TicketSprintScopeChange> TicketSprintScopeChanges => Collection<TicketSprintScopeChange>();
    public IMongoCollection<TicketSavedFilter> TicketSavedFilters => Collection<TicketSavedFilter>();
    public IMongoCollection<TicketWatcher> TicketWatchers => Collection<TicketWatcher>();
    public IMongoCollection<TicketWorkLog> TicketWorkLogs => Collection<TicketWorkLog>();
    public IMongoCollection<TicketVersion> TicketVersions => Collection<TicketVersion>();
    public IMongoCollection<TicketComponent> TicketComponents => Collection<TicketComponent>();
    public IMongoCollection<TicketFixVersion> TicketFixVersions => Collection<TicketFixVersion>();
    public IMongoCollection<TicketComponentLink> TicketComponentLinks => Collection<TicketComponentLink>();
    public IMongoCollection<TicketBoardCardLayout> TicketBoardCardLayouts => Collection<TicketBoardCardLayout>();
    public IMongoCollection<TicketIssueLinkType> TicketIssueLinkTypes => Collection<TicketIssueLinkType>();
    public IMongoCollection<TicketIssueLink> TicketIssueLinks => Collection<TicketIssueLink>();

    protected override void CreateModel(IMongoModelBuilder modelBuilder)
    {
        base.CreateModel(modelBuilder);
        modelBuilder.ConfigureTicketing();
    }
}
