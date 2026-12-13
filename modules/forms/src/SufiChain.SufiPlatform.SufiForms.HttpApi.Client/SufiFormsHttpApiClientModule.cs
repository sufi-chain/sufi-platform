using Volo.Abp.Http.Client;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiForms;

[DependsOn(
    typeof(SufiFormsApplicationContractsModule),
    typeof(AbpHttpClientModule))]
public class SufiFormsHttpApiClientModule : AbpModule
{
}
