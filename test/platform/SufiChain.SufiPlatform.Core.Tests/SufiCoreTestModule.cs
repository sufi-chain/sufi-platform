using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.Autofac;
using Volo.Abp.Modularity;
using Volo.Abp.Testing;

namespace SufiChain.SufiPlatform.Core.Tests;

[DependsOn(
    typeof(SufiModule),
    typeof(SufiChain.SufiPlatform.Ddd.SufiDddApplicationModule),
    typeof(AbpAutofacModule),
    typeof(AbpTestBaseModule))]
public class SufiCoreTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAlwaysAllowAuthorization();
    }
}
