using Shouldly;
using SufiChain.SufiPlatform.Caching;
using SufiChain.SufiPlatform.Core;
using SufiChain.SufiPlatform.Ddd;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Autofac;
using Volo.Abp.Modularity;
using Volo.Abp.Testing;
using Xunit;

namespace SufiChain.SufiPlatform.Core.Tests;

public class CacheManagementAuthorizationTests : AbpIntegratedTest<CacheManagementAuthorizationTestModule>
{
    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options)
    {
        options.UseAutofac();
    }

    [Fact]
    public async Task Anonymous_caller_cannot_list_caches()
    {
        var service = GetRequiredService<ICacheManagementAppService>();

        await Should.ThrowAsync<AbpAuthorizationException>(() => service.GetListAsync());
    }
}

[DependsOn(
    typeof(SufiModule),
    typeof(SufiDddApplicationModule),
    typeof(AbpAutofacModule),
    typeof(AbpTestBaseModule))]
public class CacheManagementAuthorizationTestModule : AbpModule
{
}
