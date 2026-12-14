using SufiChain.SufiPlatform.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCom;

[DependsOn(
    typeof(SufiComApplicationContractsModule),
    typeof(SufiAspNetCoreMvcModule)
)]
public class SufiComHttpApiModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        PreConfigure<AbpAspNetCoreMvcOptions>(options =>
        {
            options.ConventionalControllers.Create(
                typeof(SufiComApplicationContractsModule).Assembly,
                opts =>
                {
                    opts.RootPath = SufiComRemoteServiceConsts.ModuleName;
                    opts.RemoteServiceName = SufiComRemoteServiceConsts.RemoteServiceName;
                });
        });
    }
}
