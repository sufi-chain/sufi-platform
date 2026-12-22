using Volo.Abp;
using Volo.Abp.Autofac;
using Volo.Abp.Modularity;
using Volo.Abp.Testing;

namespace SufiChain.SufiPlatform.Validation.Tests;

[DependsOn(
    typeof(SufiValidationModule),
    typeof(AbpAutofacModule),
    typeof(AbpTestBaseModule))]
public class SufiValidationTestModule : AbpModule
{
}
