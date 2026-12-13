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
public class TicketingDbContext : AbpDbContext<TicketingDbContext>, ITicketingDbContext
{
    public DbSet<Ticket> Tickets { get; set; } = null!;
    public DbSet<TicketComment> TicketComments { get; set; } = null!;
    public DbSet<TicketCommentAttachment> TicketCommentAttachments { get; set; } = null!;
    public DbSet<TicketEvent> TicketEvents { get; set; } = null!;
    public DbSet<TicketFinanceEventReceipt> TicketFinanceEventReceipts { get; set; } = null!;
    public DbSet<TicketNumberSequence> TicketNumberSequences { get; set; } = null!;
    public DbSet<ProjectTicketNumberSequence> ProjectTicketNumberSequences { get; set; } = null!;
    public DbSet<SlaPolicy> SlaPolicies { get; set; } = null!;
    public DbSet<SlaTarget> SlaTargets { get; set; } = null!;
    public DbSet<RoutingRule> RoutingRules { get; set; } = null!;
    public DbSet<WorkQueue> WorkQueues { get; set; } = null!;
    public DbSet<PriorityRule> PriorityRules { get; set; } = null!;
    public DbSet<AgentStatus> AgentStatuses { get; set; } = null!;
    public DbSet<AgentCapacity> AgentCapacities { get; set; } = null!;
    public DbSet<NotificationPreference> NotificationPreferences { get; set; } = null!;
    public DbSet<TicketIntakeProfile> TicketIntakeProfiles { get; set; } = null!;
    public DbSet<TicketIntakeCategory> TicketIntakeCategories { get; set; } = null!;
    public DbSet<TicketIntakeFormBinding> TicketIntakeFormBindings { get; set; } = null!;
    public DbSet<TicketIntakeDraft> TicketIntakeDrafts { get; set; } = null!;
    public DbSet<TicketWorkflow> TicketWorkflows { get; set; } = null!;
    public DbSet<TicketWorkflowStatus> TicketWorkflowStatuses { get; set; } = null!;
    public DbSet<TicketWorkflowTransition> TicketWorkflowTransitions { get; set; } = null!;
    public DbSet<TicketStatusHistory> TicketStatusHistory { get; set; } = null!;
    public DbSet<ProjectBudget> ProjectBudgets { get; set; } = null!;
    public DbSet<BudgetWorkLogBlockSetting> BudgetWorkLogBlockSettings { get; set; } = null!;
    public DbSet<RoleHourlyCostRate> RoleHourlyCostRates { get; set; } = null!;
    public DbSet<PersonHourlyCostRate> PersonHourlyCostRates { get; set; } = null!;
    public DbSet<BudgetManualCostLine> BudgetManualCostLines { get; set; } = null!;
    public DbSet<TicketAutomationRule> TicketAutomationRules { get; set; } = null!;
    public DbSet<TicketAutomationCondition> TicketAutomationConditions { get; set; } = null!;
    public DbSet<TicketAutomationAction> TicketAutomationActions { get; set; } = null!;
    public DbSet<TicketAutomationRuleRun> TicketAutomationRuleRuns { get; set; } = null!;
    public DbSet<TicketIssueType> TicketIssueTypes { get; set; } = null!;
    public DbSet<TicketCustomFieldIndex> TicketCustomFieldIndexes { get; set; } = null!;
    public DbSet<TicketBoard> TicketBoards { get; set; } = null!;
    public DbSet<TicketBoardColumn> TicketBoardColumns { get; set; } = null!;
    public DbSet<TicketSprint> TicketSprints { get; set; } = null!;
    public DbSet<TicketSprintScopeChange> TicketSprintScopeChanges { get; set; } = null!;
    public DbSet<TicketSavedFilter> TicketSavedFilters { get; set; } = null!;
    public DbSet<TicketWatcher> TicketWatchers { get; set; } = null!;
    public DbSet<TicketWorkLog> TicketWorkLogs { get; set; } = null!;
    public DbSet<TicketVersion> TicketVersions { get; set; } = null!;
    public DbSet<TicketComponent> TicketComponents { get; set; } = null!;
    public DbSet<TicketFixVersion> TicketFixVersions { get; set; } = null!;
    public DbSet<TicketComponentLink> TicketComponentLinks { get; set; } = null!;
    public DbSet<TicketBoardCardLayout> TicketBoardCardLayouts { get; set; } = null!;
    public DbSet<TicketBoardCardField> TicketBoardCardFields { get; set; } = null!;
    public DbSet<TicketIssueLinkType> TicketIssueLinkTypes { get; set; } = null!;
    public DbSet<TicketIssueLink> TicketIssueLinks { get; set; } = null!;

    public TicketingDbContext(DbContextOptions<TicketingDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ConfigureTicketing();
    }
}
