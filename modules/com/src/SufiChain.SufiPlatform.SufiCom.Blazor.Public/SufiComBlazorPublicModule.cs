using SufiChain.SufiPlatform.SufiCom;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Public;

[DependsOn(typeof(SufiComApplicationContractsModule))]
public class SufiComBlazorPublicModule : AbpModule
{
}
