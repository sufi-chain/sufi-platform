using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiForms;

[DependsOn(
    typeof(SufiFormsApplicationContractsModule),
    typeof(SufiAspNetCoreMvcModule))]
public class SufiFormsHttpApiModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpAspNetCoreMvcOptions>(options =>
        {
            // Integration services are in-process contracts. This flag is what publishes
            // them under /integration-api. HTTP callers still need the permission filter below.
            options.ExposeIntegrationServices = true;
        });
        context.Services.Configure<MvcOptions>(options =>
        {
            options.Conventions.Add(new FormDefinitionIntegrationAuthorizationConvention());
        });
        context.Services.AddFormsPublicSubmitRateLimiter();
    }
}
