using Microsoft.Extensions.Configuration;

using Microsoft.Extensions.DependencyInjection;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using SufiChain.SufiPlatform.SufiAI;


using SufiChain.SufiPlatform.Ddd;

using SufiChain.SufiPlatform.Settings;

using Volo.Abp;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Modularity;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare;



[DependsOn(

    typeof(SufiAIHooshvareApplicationContractsModule),

    typeof(SufiAIHooshvareDomainModule),

    typeof(SufiAIApplicationModule),

    typeof(SufiSettingsDomainModule),

    typeof(SufiDddApplicationModule),

    typeof(AbpBackgroundWorkersModule))]

public class SufiAIHooshvareApplicationModule : AbpModule

{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        // Seed contributors implement IPlatformHooshvareSeedSource, but ABP's default convention only
        // exposes interfaces whose name matches the class name (IDataSeedContributor), so the editor's
        // "reset to defaults" found no source and failed for every static Hooshvare (sufi-chain#340).
        context.Services.OnExposing(PlatformHooshvareSeedSourceExposure.Expose);

        // Audience filters implement IHooshvareRagMetadataContributor, but the interface name matches no
        // filter class, so the retrieval service resolved an empty contributor list and never applied the
        // KB visibility filter (sufi-chain#549).
        context.Services.OnExposing(HooshvareRagMetadataContributorExposure.Expose);
    }


    public override void ConfigureServices(ServiceConfigurationContext context)

    {

        var configuration = context.Services.GetConfiguration();

        Configure<HooshvareContextOptions>(configuration.GetSection("AI:Hooshvare:Context"));

        Configure<HooshvareContextOptions>(configuration.GetSection("SufiAI:Hooshvare:Context"));

        Configure<HooshvareAuditOptions>(configuration.GetSection("AI:Hooshvare:Audit"));

        Configure<HooshvareAuditOptions>(configuration.GetSection("SufiAI:Hooshvare:Audit"));

        Configure<HooshvareKnowledgeOptions>(configuration.GetSection("AI:Hooshvare:Knowledge"));

        Configure<HooshvareKnowledgeOptions>(configuration.GetSection("SufiAI:Hooshvare:Knowledge"));

    }

    public override async Task OnApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        await context.AddBackgroundWorkerAsync<Agents.ChatAgentRoutineWorker>();
    }

}

