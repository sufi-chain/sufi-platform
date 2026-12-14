using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.Authorization;
using SufiChain.SufiPlatform.SufiCom.Providers.Sms.Kavenegar;
using Volo.Abp;
using Volo.Abp.Modularity;
using Volo.Abp.Autofac;
using Volo.Abp.Testing;
namespace SufiChain.SufiPlatform.SufiCom;

[DependsOn(
    typeof(SufiComDomainModule),
    typeof(AbpTestBaseModule),
    typeof(AbpAutofacModule),
    typeof(SufiAuthorizationModule),
    typeof(SufiComProvidersSmsKavenegarModule)
)]
public class SufiComTestBaseModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAlwaysAllowAuthorization();
    }
}
