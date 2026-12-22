using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.Account.Localization;
using SufiChain.SufiPlatform.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc.Localization;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.Account;

[DependsOn(
    typeof(SufiAccountApplicationContractsModule),
    typeof(SufiAspNetCoreMvcModule)
)]
public class SufiAccountHttpApiModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        PreConfigure<AbpMvcDataAnnotationsLocalizationOptions>(options =>
        {
            options.AddAssemblyResource(
                typeof(SufiAccountResource),
                typeof(SufiAccountApplicationContractsModule).Assembly);
        });

        PreConfigure<IMvcBuilder>(mvcBuilder =>
        {
        });
    }
}
