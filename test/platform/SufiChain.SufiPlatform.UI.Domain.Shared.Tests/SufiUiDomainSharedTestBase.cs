using Volo.Abp;
using Volo.Abp.Testing;

namespace SufiChain.SufiPlatform.UI.Domain.Shared.Tests;

public abstract class SufiUiDomainSharedTestBase : AbpIntegratedTest<SufiUiDomainSharedTestModule>
{
    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options)
    {
        options.UseAutofac();
    }
}
