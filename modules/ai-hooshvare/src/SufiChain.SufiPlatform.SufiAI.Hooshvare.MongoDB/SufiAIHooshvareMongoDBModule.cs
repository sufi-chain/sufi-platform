using Microsoft.Extensions.DependencyInjection;

using Volo.Abp;

using Volo.Abp.Modularity;



using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.MongoDB;



[DependsOn(

    typeof(SufiAIHooshvareDomainModule),

    typeof(AbpMongoDbModule))]

public class SufiAIHooshvareMongoDBModule : AbpModule

{

    public override void ConfigureServices(ServiceConfigurationContext context)

    {

        context.Services.AddMongoDbContext<AIHooshvareMongoDbContext>(options =>

        {

            options.AddDefaultRepositories();

            options.AddRepository<

                SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.HooshvareDefinition,

                SufiChain.SufiPlatform.SufiAI.Hooshvare.MongoDB.Hooshvare.MongoHooshvareDefinitionRepository>();

            options.AddRepository<

                SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.HooshvarePlaygroundSessionState,

                SufiChain.SufiPlatform.SufiAI.Hooshvare.MongoDB.Hooshvare.MongoHooshvarePlaygroundSessionStateRepository>();

            options.AddRepository<

                SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.HooshvareImprovementProposal,

                SufiChain.SufiPlatform.SufiAI.Hooshvare.MongoDB.Hooshvare.MongoHooshvareImprovementProposalRepository>();

            options.AddRepository<

                SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.HooshvareDefinitionOverride,

                SufiChain.SufiPlatform.SufiAI.Hooshvare.MongoDB.Hooshvare.MongoHooshvareDefinitionOverrideRepository>();

            options.AddRepository<

                SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.HooshvareRagProjectBinding,

                SufiChain.SufiPlatform.SufiAI.Hooshvare.MongoDB.Hooshvare.MongoHooshvareRagProjectBindingRepository>();

        });

    }



    public override async Task OnApplicationInitializationAsync(

        ApplicationInitializationContext context)

    {

        await context.ServiceProvider

            .GetRequiredService<AIHooshvareMongoDbIndexesInitializer>()

            .CreateIndexesAsync();

    }

}

