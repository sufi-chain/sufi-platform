using System.Globalization;
using Microsoft.Extensions.Caching.Distributed;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using SufiChain.SufiPlatform.SufiCMS;

namespace SufiChain.SufiPlatform.SufiCMS.Caching;

/// <summary>
/// Bumps the public render epoch when a page or post is published, updated, unpublished, or deleted.
/// The epoch lives in the distributed cache, so PublicHost drops stored HTML without sharing this process.
/// Page and post documents are not stored; the epoch drops the blog index, home, and other cached CMS pages.
/// </summary>
public class CmsPublicRenderCacheInvalidator :
    IDistributedEventHandler<CMSContentPublishedEto>,
    IDistributedEventHandler<CMSContentUnpublishedEto>,
    IDistributedEventHandler<CMSContentDeletedEto>,
    IDistributedEventHandler<SufiCMSContentChangedEto>,
    ITransientDependency
{
    private readonly IDistributedCache _cache;

    public CmsPublicRenderCacheInvalidator(IDistributedCache cache)
    {
        _cache = cache;
    }

    public virtual Task HandleEventAsync(CMSContentPublishedEto eventData) => BumpAsync();

    public virtual Task HandleEventAsync(CMSContentUnpublishedEto eventData) => BumpAsync();

    public virtual Task HandleEventAsync(CMSContentDeletedEto eventData) => BumpAsync();

    public virtual Task HandleEventAsync(SufiCMSContentChangedEto eventData) => BumpAsync();

    protected virtual async Task BumpAsync()
    {
        var current = await _cache.GetStringAsync(CmsPublicRenderCacheKeys.Epoch);
        var next = long.TryParse(current, NumberStyles.Integer, CultureInfo.InvariantCulture, out var epoch)
            ? epoch + 1
            : 1;
        await _cache.SetStringAsync(
            CmsPublicRenderCacheKeys.Epoch,
            next.ToString(CultureInfo.InvariantCulture));
    }
}
