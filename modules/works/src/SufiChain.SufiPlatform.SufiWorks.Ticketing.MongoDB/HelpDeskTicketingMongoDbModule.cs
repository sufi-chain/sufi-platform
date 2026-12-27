using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Automation;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Agents;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Boards;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.MongoDB;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Notifications;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.PriorityRules;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Routing;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Sla;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.CustomFields;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.IssueTypes;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Links;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.MongoDB.Search;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Search;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;
using Volo.Abp.Data;
using Volo.Abp.Modularity;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing;

[DependsOn(
    typeof(HelpDeskTicketingDomainModule),
    typeof(HelpDeskMongoDbModule),
    typeof(AbpMongoDbModule)
)]
public class HelpDeskTicketingMongoDbModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        TicketingBsonClassMaps.Register();
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddMongoDbContext<TicketingMongoDbContext>(options =>
        {
            options.AddDefaultRepositories(includeAllEntities: true);
            options.AddRepository<Ticket, MongoTicketRepository>();
            options.AddRepository<TicketBoard, MongoTicketBoardRepository>();
            options.AddRepository<TicketWorkflow, MongoTicketWorkflowRepository>();
            options.AddRepository<TicketBoardCardLayout, MongoTicketBoardCardLayoutRepository>();
            options.AddRepository<TicketIssueType, MongoTicketIssueTypeRepository>();
            options.AddRepository<TicketCustomFieldIndex, MongoTicketCustomFieldIndexRepository>();
            options.AddRepository<TicketNumberSequence, MongoTicketNumberSequenceRepository>();
            options.AddRepository<ProjectTicketNumberSequence, MongoProjectTicketNumberSequenceRepository>();
            options.AddRepository<SlaPolicy, MongoSlaPolicyRepository>();
            options.AddRepository<RoutingRule, MongoRoutingRuleRepository>();
            options.AddRepository<WorkQueue, MongoWorkQueueRepository>();
            options.AddRepository<PriorityRule, MongoPriorityRuleRepository>();
            options.AddRepository<TicketAutomationRule, MongoTicketAutomationRuleRepository>();
            options.AddRepository<TicketAutomationRuleRun, MongoTicketAutomationRuleRunRepository>();
            options.AddRepository<AgentStatus, MongoAgentStatusRepository>();
            options.AddRepository<AgentCapacity, MongoAgentCapacityRepository>();
            options.AddRepository<NotificationPreference, MongoNotificationPreferenceRepository>();
            options.AddRepository<TicketIssueLink, MongoTicketIssueLinkRepository>();
            options.AddRepository<TicketIssueLinkType, MongoTicketIssueLinkTypeRepository>();
        });

        context.Services.TryAddTransient<ITicketJqlCustomFieldIndex, MongoTicketJqlCustomFieldIndex>();

        Configure<AbpDbConnectionOptions>(options =>
        {
            options.Databases.Configure(HelpDeskTicketingDbProperties.ConnectionStringName, db =>
            {
                db.IsUsedByTenants = true;
            });
        });
    }
}
