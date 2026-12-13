using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.HelpDesk;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Agents;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Notifications;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.PriorityRules;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Routing;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Sla;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.CustomFields;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore.Search;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.IssueTypes;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Links;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Search;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing;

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
