using Shouldly;
using SufiChain.SufiPlatform.Ddd;
using Volo.Abp.Application;
using Volo.Abp.Modularity;
using Xunit;

namespace SufiChain.SufiPlatform.Core.Tests;

public class SufiDddApplicationModuleTests
{
    [Fact]
    public void Application_module_depends_on_abp_ddd_application()
    {
        var dependsOn = typeof(SufiDddApplicationModule)
            .GetCustomAttributes(typeof(DependsOnAttribute), inherit: false)
            .Cast<DependsOnAttribute>()
            .SelectMany(attribute => attribute.DependedTypes);

        dependsOn.ShouldContain(typeof(AbpDddApplicationModule));
    }
}
