using System.Globalization;
using Microsoft.Extensions.Caching.Distributed;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.ETOs;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Search;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.EventHandlers;

/// <summary>
/// Drops cached public knowledge-base HTML after an article is published, updated, unpublished, or deleted.
/// The epoch is the cross-host signal. Per-article search keys are removed in the same pass.
/// </summary>
public class KbPublicRenderCacheInvalidator :
    IDistributedEventHandler<KBArticlePublishedEto>,
    IDistributedEventHandler<KBArticleUpdatedEto>,
    IDistributedEventHandler<KBArticleUnpublishedEto>,
    IDistributedEventHandler<KBArticleDeletedEto>,
    ITransientDependency
{
    private readonly IDistributedCache _cache;

    public KbPublicRenderCacheInvalidator(IDistributedCache cache)
    {
        _cache = cache;
    }

    public virtual Task HandleEventAsync(KBArticlePublishedEto eventData) => EvictAsync(eventData);

    public virtual Task HandleEventAsync(KBArticleUpdatedEto eventData) => EvictAsync(eventData);

    public virtual Task HandleEventAsync(KBArticleUnpublishedEto eventData) => EvictAsync(eventData);

    public virtual Task HandleEventAsync(KBArticleDeletedEto eventData) => EvictAsync(eventData);

    protected virtual async Task EvictAsync(KBArticleEto eventData)
    {
        var current = await _cache.GetStringAsync(KbPublicRenderCacheKeys.Epoch);
        var next = long.TryParse(current, NumberStyles.Integer, CultureInfo.InvariantCulture, out var epoch)
            ? epoch + 1
            : 1;
        await _cache.SetStringAsync(
            KbPublicRenderCacheKeys.Epoch,
            next.ToString(CultureInfo.InvariantCulture));

        foreach (var key in KBSearchCacheKeys.ArticleInvalidationKeys(
                     eventData.TenantId,
                     eventData.ProjectId,
                     eventData.LanguageCode,
                     eventData.Slug))
        {
            await _cache.RemoveAsync(key);
        }
    }
}
