using Volo.Abp;
using Volo.Abp.Autofac;
using Volo.Abp.Modularity;
using Volo.Abp.Testing;

namespace SufiChain.SufiPlatform.UI.Domain.Shared.Tests;

[DependsOn(
    typeof(SufiUiDomainSharedModule),
    typeof(AbpAutofacModule),
    typeof(AbpTestBaseModule))]
public class SufiUiDomainSharedTestModule : AbpModule
{
}
