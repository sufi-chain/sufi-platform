using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Http.Client;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCom;

[DependsOn(
    typeof(SufiComApplicationContractsModule),
    typeof(AbpHttpClientModule)
)]
public class SufiComHttpApiClientModule : AbpModule
{
    /// <summary>Kept for source compatibility. The relay remote service name.</summary>
    public const string ForeignHostHttpClientName = SufiComForeignHostGatewayModule.RemoteServiceName;

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddHttpClientProxies(
            typeof(SufiComApplicationContractsModule).Assembly,
            remoteServiceConfigurationName: SufiComRemoteServiceConsts.RemoteServiceName);

        // The ForeignHost Telegram gateway is intentionally NOT registered here. Client apps (MAUI,
        // WebAssembly) must never hold the ForeignHost HMAC key. Server hosts add
        // SufiComForeignHostGatewayModule instead.
    }
}
