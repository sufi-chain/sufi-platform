using Microsoft.AspNetCore.Mvc;

using Microsoft.Extensions.DependencyInjection;

using Microsoft.Extensions.DependencyInjection.Extensions;

using SufiChain.SufiPlatform.SufiAI.Hooshvare;

using SufiChain.SufiPlatform.AspNetCore.Mvc;

using SufiChain.SufiPlatform.SufiCom.Communication;

using SufiChain.SufiPlatform.SufiCom.Configuration;

using SufiChain.SufiPlatform.SufiCom.Sms;

using SufiChain.SufiPlatform.SufiCom.Templates;

using SufiChain.SufiPlatform.SufiCom.VoiceCall;


using SufiChain.SufiPlatform.Ddd;

using SufiChain.SufiPlatform.Settings;

using SufiChain.SufiPlatform.Tags;

using SufiChain.SufiPlatform.TextTemplating;

using SufiChain.SufiPlatform.TextTemplating.Scriban;

using Volo.Abp.AspNetCore.Mvc;

using Volo.Abp.BackgroundWorkers;

using Volo.Abp.Modularity;

using Volo.Abp;



using Volo.Abp.Mapperly;

namespace SufiChain.SufiPlatform.SufiCom;



[DependsOn(

    typeof(SufiComDomainModule),

    typeof(SufiComApplicationContractsModule),

    typeof(SufiAIHooshvareApplicationContractsModule),

    typeof(SufiAIHooshvareApplicationModule),

    typeof(SufiDddApplicationModule),


    typeof(SufiAspNetCoreMvcModule),

    typeof(AbpMapperlyModule),

    typeof(SufiComModule),

    typeof(SufiSettingsDomainModule),

    typeof(SufiTagsDomainModule),

    typeof(SufiTextTemplatingScribanModule),

    typeof(AbpBackgroundWorkersModule)

)]

public class SufiComApplicationModule : AbpModule

{

    public override void PreConfigureServices(ServiceConfigurationContext context)

    {

        Configure<AbpAspNetCoreMvcOptions>(options =>

        {

            options.ConventionalControllers

                .Create(typeof(SufiComApplicationModule).Assembly, opts =>

                {

                    opts.RootPath = "communication";

                });

        });

    }



    public override void ConfigureServices(ServiceConfigurationContext context)

    {

        context.Services.AddTransient<ISufiComService, SufiComService>();

        context.Services.Configure<MvcOptions>(options =>

        {

            options.Conventions.Add(new SmsProviderFactoryHttpAuthorizationConvention());

        });



        // Per-connection Telegram send throttling options (SufiCom:Telegram:RateLimits).

        Configure<TelegramRateLimitOptions>(context.Services.GetConfiguration()

            .GetSection(TelegramRateLimitOptions.SectionName));



        context.Services.Replace(ServiceDescriptor.Singleton<ISmsSender, SufiComSmsSender>());

        context.Services.Replace(ServiceDescriptor.Singleton<IVoiceCallSender, SufiComVoiceCallSender>());

        context.Services.AddMapperlyObjectMapper<SufiComApplicationModule>();



        Configure<SufiTextTemplatingOptions>(options =>

        {

            options.ContentContributors.Remove(typeof(SufiComTemplateContentContributor));

            options.ContentContributors.Add(typeof(SufiComTemplateContentContributor));

        });

    }



    public override async Task OnApplicationInitializationAsync(ApplicationInitializationContext context)

    {

        await context.AddBackgroundWorkerAsync<ChannelMessageAuditCleanupWorker>();

    }

}

