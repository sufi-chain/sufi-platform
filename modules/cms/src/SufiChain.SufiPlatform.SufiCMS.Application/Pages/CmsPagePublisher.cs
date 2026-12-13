using SufiChain.SufiPlatform.SufiCMS.Caching;
using SufiChain.SufiPlatform.SufiCMS.Html;
using SufiChain.SufiPlatform.SufiCMS.Permissions;
using Volo.Abp;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;

namespace SufiChain.SufiPlatform.SufiCMS.Pages;

/// <summary>Publishes, unpublishes and deletes pages and raises cache/webhook integration events.</summary>
public class CmsPagePublisher : ITransientDependency
{
    protected IPageRepository PageRepository { get; }
    protected CmsPageDraftService DraftService { get; }
    protected IPermissionChecker PermissionChecker { get; }
    protected IDistributedEventBus EventBus { get; }
    protected IGuidGenerator GuidGenerator { get; }
    protected ICurrentTenant CurrentTenant { get; }
    protected IClock Clock { get; }

    public CmsPagePublisher(
        IPageRepository pageRepository,
        CmsPageDraftService draftService,
        IPermissionChecker permissionChecker,
        IDistributedEventBus eventBus,
        IGuidGenerator guidGenerator,
        ICurrentTenant currentTenant,
        IClock clock)
    {
        PageRepository = pageRepository;
        DraftService = draftService;
        PermissionChecker = permissionChecker;
        EventBus = eventBus;
        GuidGenerator = guidGenerator;
        CurrentTenant = currentTenant;
        Clock = clock;
    }

    /// <param name="checkPermissions">False only for trusted system callers such as the scheduled-publish worker.</param>
    public virtual async Task<IReadOnlyList<PageVariant>> PublishAsync(Page page, string? culture, bool checkPermissions = true)
    {
        var targets = culture == null
            ? page.Variants.ToList()
            : new List<PageVariant> { page.FindVariant(culture) ?? throw new BusinessException(CMSErrorCodes.PageVariantNotFound).WithData("culture", culture) };

        if (checkPermissions)
        {
            if (!await PermissionChecker.IsGrantedAsync(CMSPermissions.Pages.Publish))
            {
                throw new BusinessException(CMSErrorCodes.PublishPermissionRequired);
            }

            var publishesScript = targets
                .Concat(page.Variants.Where(v => v.IsPublished))
                .Any(v => v.DraftScriptDiffersFromPublished());
            if (publishesScript && !await PermissionChecker.IsGrantedAsync(CMSPermissions.Pages.EditScripts))
            {
                throw new BusinessException(CMSErrorCodes.ScriptPermissionRequired);
            }
        }

        var published = page.Publish(Clock.Now, v => CmsHtml.Hash(v.DraftHtml, v.DraftCss, v.DraftJs, v.Title), culture);
        var themed = new List<PageVariant>();
        foreach (var variant in page.Variants)
        {
            if (published.Any(item => item.Id == variant.Id) || !variant.IsPublished)
            {
                continue;
            }

            var hash = CmsHtml.Hash(variant.PublishedHtml, variant.DraftCss, variant.DraftJs, variant.PublishedTitle);
            if (variant.CopyDraftAssetsToPublished(hash))
            {
                themed.Add(variant);
            }
        }

        await PageRepository.UpdateAsync(page, autoSave: true);

        foreach (var variant in published)
        {
            await DraftService.RecordRevisionAsync(page.Id, variant.Culture, variant.DraftHtml, variant.DraftCss, variant.DraftJs, PageRevisionSource.Publish);
            await DraftService.RebuildMediaUsageAsync(page, variant);
            await EventBus.PublishAsync(Stamp(new CMSContentPublishedEto
            {
                PageId = page.Id,
                Kind = page.Kind,
                Slug = page.Slug,
                Culture = variant.Culture,
                PublishedHash = variant.PublishedHash
            }));
        }

        foreach (var variant in themed)
        {
            await DraftService.RecordRevisionAsync(
                page.Id, variant.Culture, variant.PublishedHtml ?? string.Empty, variant.PublishedCss, variant.PublishedJs, PageRevisionSource.Publish);
            await DraftService.RebuildMediaUsageAsync(page, variant);
            await EventBus.PublishAsync(Stamp(new CMSContentPublishedEto
            {
                PageId = page.Id,
                Kind = page.Kind,
                Slug = page.Slug,
                Culture = variant.Culture,
                PublishedHash = variant.PublishedHash
            }));
        }

        await PublishChangedAsync(page);
        return published;
    }

    public virtual async Task UnpublishAsync(Page page)
    {
        page.Unpublish();
        await PageRepository.UpdateAsync(page, autoSave: true);
        await EventBus.PublishAsync(Stamp(new CMSContentUnpublishedEto { PageId = page.Id, Kind = page.Kind, Slug = page.Slug }));
        await PublishChangedAsync(page);
    }

    public virtual async Task DeleteAsync(Page page)
    {
        var wasLive = page.Status == PageStatus.Published;
        await PageRepository.DeleteAsync(page, autoSave: true);
        await EventBus.PublishAsync(Stamp(new CMSContentDeletedEto { PageId = page.Id, Kind = page.Kind, Slug = page.Slug }));
        if (wasLive)
        {
            await PublishChangedAsync(page);
        }
    }

    public virtual Task PublishChangedAsync(Page page, string? culture = null)
    {
        return EventBus.PublishAsync(Stamp(new SufiCMSContentChangedEto
        {
            PageId = page.Id,
            Culture = culture,
            Buckets = CMSCacheBuckets.ForPageChange(page.Id, page.Kind)
        }));
    }

    public virtual Task PublishSiteChangedAsync()
    {
        return EventBus.PublishAsync(Stamp(new SufiCMSContentChangedEto
        {
            Buckets = new List<string> { CMSCacheBuckets.Site, CMSCacheBuckets.Pages, CMSCacheBuckets.Navigation, CMSCacheBuckets.Sitemap }
        }));
    }

    protected virtual T Stamp<T>(T eto) where T : SufiChain.SufiPlatform.EventBus.SufiIntegrationEto
    {
        eto.Id = GuidGenerator.Create();
        eto.TenantId = CurrentTenant.Id;
        eto.OccurredAt = Clock.Now;
        return eto;
    }
}
