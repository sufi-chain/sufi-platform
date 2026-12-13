using Microsoft.Extensions.DependencyInjection;

using SufiChain.SufiPlatform.SufiForms.Fill;

using Volo.Abp;

using SufiChain.SufiPlatform.FileManager;

using SufiChain.SufiPlatform.FileManager.Configuration;

using SufiChain.SufiPlatform.Localization;

using SufiChain.SufiPlatform.Identity;

using SufiChain.SufiPlatform.SufiForms.Configuration;

using SufiChain.SufiPlatform.Tags;

using SufiChain.SufiPlatform.SufiAI.Hooshvare;


using SufiChain.SufiPlatform.SufiCom.Chat;

using Volo.Abp.BackgroundJobs;

using Volo.Abp.Caching;

using Volo.Abp.Mapperly;

using Volo.Abp.Modularity;



namespace SufiChain.SufiPlatform.SufiForms;



[DependsOn(

    typeof(SufiFormsDomainModule),

    typeof(SufiFormsApplicationContractsModule),

    typeof(SufiIdentityDomainModule),

    typeof(SufiIdentityApplicationContractsModule),

    typeof(SufiAIHooshvareApplicationModule),

    typeof(SufiComChatApplicationModule),

    typeof(SufiTagsApplicationModule),

    typeof(SufiFileManagerApplicationModule),

    typeof(SufiLocalizationApplicationContractsModule),

    typeof(AbpCachingModule),

    typeof(AbpMapperlyModule),

    typeof(AbpBackgroundJobsModule)

)]
public class SufiFormsApplicationModule : AbpModule

{

    public override void ConfigureServices(ServiceConfigurationContext context)

    {

        context.Services.AddMapperlyObjectMapper<SufiFormsApplicationModule>();



        Configure<FileManagerOptions>(options => new SufiFormsOptions().AddDefaultFileStructure(options));

        Configure<FormFillSessionCacheOptions>(

            context.Services.GetConfiguration().GetSection(FormFillSessionCacheOptions.SectionName));

    }

}

