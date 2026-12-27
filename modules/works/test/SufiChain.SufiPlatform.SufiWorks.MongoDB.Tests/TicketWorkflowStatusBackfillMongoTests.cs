using SufiChain.SufiPlatform.SufiWorks.Ticketing;
using Volo.Abp;
using Volo.Abp.Autofac;
using Volo.Abp.Data;
using Volo.Abp.Modularity;
using Volo.Abp.Testing;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing;

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(AbpTestBaseModule),
    typeof(HelpDeskTicketingMongoDbModule))]
public class TicketWorkflowStatusBackfillMongoModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var connectionString = HelpDeskProjectAccessMongoRunner.CreateConnectionString();
        Configure<AbpUnitOfWorkDefaultOptions>(options =>
            options.TransactionBehavior = UnitOfWorkTransactionBehavior.Disabled);
        Configure<AbpDbConnectionOptions>(options =>
        {
            options.ConnectionStrings.Default = connectionString;
            options.ConnectionStrings[SufiWorksDbProperties.ConnectionStringName] = connectionString;
            options.ConnectionStrings[HelpDeskTicketingDbProperties.ConnectionStringName] = connectionString;
        });
    }
}

public class MongoTicketWorkflowStatusBackfillTests
    : TicketWorkflowStatusBackfillPersistenceTests<TicketWorkflowStatusBackfillMongoModule>
{
}

public class MongoTicketBoardTests
    : TicketBoardPersistenceTests<TicketWorkflowStatusBackfillMongoModule>
{
}
