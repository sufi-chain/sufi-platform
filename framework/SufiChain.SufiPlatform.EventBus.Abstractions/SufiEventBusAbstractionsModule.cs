using Volo.Abp.Caching;
using Volo.Abp.EventBus;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.EventBus;

/// <summary>
/// Registers Sufi Platform distributed-event abstractions (ETO base + idempotency store).
/// </summary>
[DependsOn(
    typeof(AbpCachingModule),
    typeof(AbpEventBusModule),
    typeof(AbpMultiTenancyModule)
)]
public class SufiEventBusAbstractionsModule : AbpModule
{
}
