using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;

using Volo.Abp.Http.Client;
namespace SufiChain.SufiPlatform.SufiCRM.Contacts;

[DependsOn(
    typeof(SufiCRMContactsApplicationContractsModule),
    typeof(AbpHttpClientModule)
)]
public class SufiCRMContactsHttpApiClientModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddHttpClientProxies(
            typeof(SufiCRMContactsApplicationContractsModule).Assembly,
            remoteServiceConfigurationName: SufiCRMContactsRemoteServiceConsts.RemoteServiceName);
    }
}
