using Volo.Abp;
using Volo.Abp.Testing;

namespace SufiChain.SufiPlatform.Core.Tests;

public abstract class SufiCoreTestBase : AbpIntegratedTest<SufiCoreTestModule>
{
    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options)
    {
        options.UseAutofac();
    }
}
