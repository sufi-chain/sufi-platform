using SufiChain.SufiPlatform.EventBus;
using SufiChain.SufiPlatform.SufiCMS;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;

namespace SufiChain.SufiPlatform.SufiCMS.Caching;

/// <summary>
/// Ensures engagement summary stamps bump when <see cref="CMSEngagementReceivedEto"/> is published
/// (integration hook for CMS and downstream modules).
/// </summary>
public class CMSEngagementReceivedEventHandler : IDistributedEventHandler<CMSEngagementReceivedEto>, ITransientDependency
{
    protected ICMSCacheStampService StampService { get; }
    protected IDistributedEventIdempotencyStore IdempotencyStore { get; }

    public CMSEngagementReceivedEventHandler(
        ICMSCacheStampService stampService,
        IDistributedEventIdempotencyStore idempotencyStore)
    {
        StampService = stampService;
        IdempotencyStore = idempotencyStore;
    }

    public virtual async Task HandleEventAsync(CMSEngagementReceivedEto eventData)
    {
        if (eventData.PageId == Guid.Empty)
        {
            return;
        }

        if (eventData.Id != Guid.Empty &&
            !await IdempotencyStore.TryBeginAsync(eventData.Id, eventData.TenantId))
        {
            return;
        }

        await StampService.BumpAsync(eventData.TenantId, CMSCacheBuckets.Engagement(eventData.PageId));
    }
}
