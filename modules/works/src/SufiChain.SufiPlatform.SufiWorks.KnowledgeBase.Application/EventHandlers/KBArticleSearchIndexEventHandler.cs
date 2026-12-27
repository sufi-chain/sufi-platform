using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.ETOs;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Search;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.EventHandlers;

public class KBArticleSearchIndexEventHandler :
    IDistributedEventHandler<KBArticlePublishedEto>,
    IDistributedEventHandler<KBArticleUpdatedEto>,
    IDistributedEventHandler<KBArticleUnpublishedEto>,
    IDistributedEventHandler<KBArticleDeletedEto>,
    ITransientDependency
{
    private readonly IKBSearchIndexUpdater _searchIndexUpdater;
    private readonly ICurrentTenant _currentTenant;

    public KBArticleSearchIndexEventHandler(
        IKBSearchIndexUpdater searchIndexUpdater,
        ICurrentTenant currentTenant)
    {
        _searchIndexUpdater = searchIndexUpdater;
        _currentTenant = currentTenant;
    }

    public virtual Task HandleEventAsync(KBArticlePublishedEto eventData)
    {
        return HandleUpsertAsync(eventData);
    }

    public virtual Task HandleEventAsync(KBArticleUpdatedEto eventData)
    {
        return eventData.Status == Articles.ArticleStatus.Published
            ? HandleUpsertAsync(eventData)
            : HandleRemoveAsync(eventData);
    }

    public virtual Task HandleEventAsync(KBArticleUnpublishedEto eventData)
    {
        return HandleRemoveAsync(eventData);
    }

    public virtual Task HandleEventAsync(KBArticleDeletedEto eventData)
    {
        return HandleRemoveAsync(eventData);
    }

    protected virtual async Task HandleUpsertAsync(KBArticleEto eventData)
    {
        using (_currentTenant.Change(eventData.TenantId))
        {
            await _searchIndexUpdater.UpsertAsync(MapToIndexArticle(eventData));
        }
    }

    protected virtual async Task HandleRemoveAsync(KBArticleEto eventData)
    {
        using (_currentTenant.Change(eventData.TenantId))
        {
            await _searchIndexUpdater.RemoveAsync(MapToIndexArticle(eventData));
        }
    }

    protected virtual KBSearchIndexArticleDto MapToIndexArticle(KBArticleEto eventData)
    {
        return new KBSearchIndexArticleDto
        {
            ArticleId = eventData.ArticleId,
            ProjectId = eventData.ProjectId,
            CategoryId = eventData.CategoryId,
            TenantId = eventData.TenantId,
            Title = eventData.Title,
            Slug = eventData.Slug,
            LanguageCode = eventData.LanguageCode,
            Status = eventData.Status
        };
    }
}
