using SufiChain.SufiPlatform.EventBus;
using SufiChain.SufiPlatform.SufiCMS;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;

namespace SufiChain.SufiPlatform.SufiCMS.Caching;

public class CMSContentChangedEventHandler : IDistributedEventHandler<SufiCMSContentChangedEto>, ITransientDependency
{
    protected ICMSCacheStampService StampService { get; }
    protected IDistributedEventIdempotencyStore IdempotencyStore { get; }

    public CMSContentChangedEventHandler(
        ICMSCacheStampService stampService,
        IDistributedEventIdempotencyStore idempotencyStore)
    {
        StampService = stampService;
        IdempotencyStore = idempotencyStore;
    }

    public virtual async Task HandleEventAsync(SufiCMSContentChangedEto eventData)
    {
        if (eventData.Id != Guid.Empty &&
            !await IdempotencyStore.TryBeginAsync(eventData.Id, eventData.TenantId))
        {
            return;
        }

        await StampService.BumpManyAsync(eventData.TenantId, eventData.Buckets);
    }
}
