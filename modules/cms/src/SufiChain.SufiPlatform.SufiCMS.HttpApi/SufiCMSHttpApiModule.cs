using Microsoft.AspNetCore.RequestLocalization;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.AspNetCore.Mvc;
using SufiChain.SufiPlatform.SufiCMS.Delivery;
using SufiChain.SufiPlatform.SufiCMS.Seo;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCMS;

[DependsOn(
    typeof(SufiCMSApplicationContractsModule),
    typeof(SufiAspNetCoreMvcModule))]
public class SufiCMSHttpApiModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        // Hand-written controllers (published CSS/JS, media, public analytics) are not
        // conventional API controllers, so MVC will not discover this assembly on its own.
        PreConfigure<IMvcBuilder>(mvcBuilder =>
        {
            mvcBuilder.AddApplicationPartIfNotExists(typeof(SufiCMSHttpApiModule).Assembly);
        });
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        context.Services.Configure<SufiCMSDeliveryOptions>(configuration.GetSection("SufiCMS:Delivery"));
        context.Services.Configure<CmsPublicCutoverOptions>(configuration.GetSection(CmsPublicCutoverOptions.SectionName));
        context.Services.AddSingleton<ICmsPublicOriginProvider, CmsPublicCutoverSiteOriginProvider>();
        context.Services.Configure<SufiCMSOutputCacheOptions>(configuration.GetSection("SufiCMS:OutputCache"));
        context.Services.AddOutputCache(options => options.AddBasePolicy(new CmsPublicOutputCachePolicy()));

        context.Services.Configure<AbpRequestLocalizationOptions>(options =>
        {
            options.RequestLocalizationOptionConfigurators.Add((_, localizationOptions) =>
            {
                localizationOptions.RequestCultureProviders.Insert(0, new CmsRouteRequestCultureProvider());
                return Task.CompletedTask;
            });
        });
    }
}
