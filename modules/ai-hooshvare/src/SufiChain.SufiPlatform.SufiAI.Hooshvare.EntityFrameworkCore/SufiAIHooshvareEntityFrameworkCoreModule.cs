using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Data;
using Volo.Abp.Modularity;


using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.EntityFrameworkCore;



[DependsOn(

    typeof(SufiAIHooshvareDomainModule),

    typeof(AbpEntityFrameworkCoreModule))]

public class SufiAIHooshvareEntityFrameworkCoreModule : AbpModule

{

    public override void ConfigureServices(ServiceConfigurationContext context)

    {

        context.Services.AddAbpDbContext<AIHooshvareDbContext>(options =>
        {

            options.AddDefaultRepositories<IAIHooshvareDbContext>();

            options.AddRepository<

                SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.HooshvareDefinition,

                SufiChain.SufiPlatform.SufiAI.Hooshvare.EntityFrameworkCore.Hooshvare.EfCoreHooshvareDefinitionRepository>();

            options.AddRepository<

                SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.HooshvarePlaygroundSessionState,

                SufiChain.SufiPlatform.SufiAI.Hooshvare.EntityFrameworkCore.Hooshvare.EfCoreHooshvarePlaygroundSessionStateRepository>();

            options.AddRepository<

                SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.HooshvareImprovementProposal,

                SufiChain.SufiPlatform.SufiAI.Hooshvare.EntityFrameworkCore.Hooshvare.EfCoreHooshvareImprovementProposalRepository>();

            options.AddRepository<
                SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.HooshvareDefinitionOverride,
                SufiChain.SufiPlatform.SufiAI.Hooshvare.EntityFrameworkCore.Hooshvare.EfCoreHooshvareDefinitionOverrideRepository>();
            options.AddRepository<
                SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.HooshvareRagProjectBinding,
                SufiChain.SufiPlatform.SufiAI.Hooshvare.EntityFrameworkCore.Hooshvare.EfCoreHooshvareRagProjectBindingRepository>();
        });

        Configure<AbpDbConnectionOptions>(options =>
        {
            options.Databases.Configure(AIHooshvareDbProperties.ConnectionStringName, database =>
            {
                database.IsUsedByTenants = true;
            });
        });
    }
}
