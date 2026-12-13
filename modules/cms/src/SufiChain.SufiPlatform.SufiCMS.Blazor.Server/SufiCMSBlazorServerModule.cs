using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Server;

[DependsOn(typeof(SufiCMSBlazorModule))]
public class SufiCMSBlazorServerModule : AbpModule
{
}
