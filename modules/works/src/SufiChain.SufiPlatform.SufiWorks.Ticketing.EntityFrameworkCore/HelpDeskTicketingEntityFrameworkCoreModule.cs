using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Automation;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Agents;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Boards;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Notifications;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.EntityFrameworkCore.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.PriorityRules;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Routing;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Sla;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.CustomFields;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.EntityFrameworkCore.Search;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.IssueTypes;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Links;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Search;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing;

[DependsOn(
    typeof(HelpDeskTicketingDomainModule),
    typeof(HelpDeskEntityFrameworkCoreModule),
    typeof(AbpEntityFrameworkCoreModule)
)]
public class HelpDeskTicketingEntityFrameworkCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpDbContext<TicketingDbContext>(options =>
        {
            options.AddDefaultRepositories<ITicketingDbContext>(includeAllEntities: true);

            options.AddRepository<Ticket, EfCoreTicketRepository>();
            options.AddRepository<TicketBoard, EfCoreTicketBoardRepository>();
            options.AddRepository<TicketWorkflow, EfCoreTicketWorkflowRepository>();
            options.AddRepository<TicketBoardCardLayout, EfCoreTicketBoardCardLayoutRepository>();
            options.AddRepository<TicketIssueType, EfCoreTicketIssueTypeRepository>();
            options.AddRepository<TicketCustomFieldIndex, EfCoreTicketCustomFieldIndexRepository>();
            options.AddRepository<TicketNumberSequence, EfCoreTicketNumberSequenceRepository>();
            options.AddRepository<ProjectTicketNumberSequence, EfCoreProjectTicketNumberSequenceRepository>();
            options.AddRepository<SlaPolicy, EfCoreSlaPolicyRepository>();
            options.AddRepository<RoutingRule, EfCoreRoutingRuleRepository>();
            options.AddRepository<WorkQueue, EfCoreWorkQueueRepository>();
            options.AddRepository<PriorityRule, EfCorePriorityRuleRepository>();
            options.AddRepository<TicketAutomationRule, EfCoreTicketAutomationRuleRepository>();
            options.AddRepository<TicketAutomationRuleRun, EfCoreTicketAutomationRuleRunRepository>();
            options.AddRepository<AgentStatus, EfCoreAgentStatusRepository>();
            options.AddRepository<AgentCapacity, EfCoreAgentCapacityRepository>();
            options.AddRepository<NotificationPreference, EfCoreNotificationPreferenceRepository>();
            options.AddRepository<TicketIssueLink, EfCoreTicketIssueLinkRepository>();
            options.AddRepository<TicketIssueLinkType, EfCoreTicketIssueLinkTypeRepository>();
        });

        context.Services.TryAddTransient<ITicketJqlCustomFieldIndex, EfCoreTicketJqlCustomFieldIndex>();

        Configure<AbpDbConnectionOptions>(options =>
        {
            options.Databases.Configure(HelpDeskTicketingDbProperties.ConnectionStringName, db =>
            {
                db.IsUsedByTenants = true;
            });
        });
    }
}
