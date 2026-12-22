using Volo.Abp;
using Volo.Abp.Testing;

namespace SufiChain.SufiPlatform.Validation.Tests;

public abstract class SufiValidationTestBase : AbpIntegratedTest<SufiValidationTestModule>
{
    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options)
    {
        options.UseAutofac();
    }
}
