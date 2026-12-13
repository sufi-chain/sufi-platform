using SufiChain.SufiPlatform.SufiCMS.Features;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.PendingActions;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Features;
using Volo.Abp.Timing;

namespace SufiChain.SufiPlatform.SufiCMS.Site;

/// <summary>
/// Edition limits. Page and locale limits treat 0 as unlimited; AI quotas treat 0 as disabled.
/// </summary>
public class CmsQuotaService : ITransientDependency
{
    protected IFeatureChecker FeatureChecker { get; }
    protected ICmsPendingActionRepository PendingActionRepository { get; }
    protected IPageRevisionRepository RevisionRepository { get; }
    protected IPageRepository PageRepository { get; }
    protected IClock Clock { get; }

    public CmsQuotaService(
        IFeatureChecker featureChecker,
        ICmsPendingActionRepository pendingActionRepository,
        IPageRevisionRepository revisionRepository,
        IPageRepository pageRepository,
        IClock clock)
    {
        FeatureChecker = featureChecker;
        PendingActionRepository = pendingActionRepository;
        RevisionRepository = revisionRepository;
        PageRepository = pageRepository;
        Clock = clock;
    }

    public virtual async Task<CmsAiUsageDto> GetUsageAsync()
    {
        return new CmsAiUsageDto
        {
            ImageGenerationsThisMonth = await GetImageGenerationsThisMonthAsync(),
            MaxImageGenerationsPerMonth = await ReadLimitAsync(CMSFeatures.MaxAiImageGenerationsPerMonth),
            PageGenerationsToday = await GetPageGenerationsTodayAsync(),
            MaxPageGenerationsPerDay = await ReadLimitAsync(CMSFeatures.MaxAiPageGenerationsPerDay),
            PageCount = await GetContentPageCountAsync(),
            MaxPages = await ReadLimitAsync(CMSFeatures.MaxPages)
        };
    }

    public virtual async Task EnsureImageGenerationAllowedAsync()
    {
        var max = await ReadLimitAsync(CMSFeatures.MaxAiImageGenerationsPerMonth);
        if (max <= 0 || await GetImageGenerationsThisMonthAsync() >= max)
        {
            throw new BusinessException(CMSErrorCodes.AiQuotaExceeded).WithData("limit", max);
        }
    }

    public virtual async Task EnsurePageGenerationAllowedAsync()
    {
        var max = await ReadLimitAsync(CMSFeatures.MaxAiPageGenerationsPerDay);
        if (max <= 0 || await GetPageGenerationsTodayAsync() >= max)
        {
            throw new BusinessException(CMSErrorCodes.AiQuotaExceeded).WithData("limit", max);
        }
    }

    public virtual async Task EnsureCanCreatePageAsync(PageKind kind)
    {
        if (kind is PageKind.Partial or PageKind.Template)
        {
            return;
        }

        var max = await ReadLimitAsync(CMSFeatures.MaxPages);
        if (max > 0 && await GetContentPageCountAsync() >= max)
        {
            throw new BusinessException(CMSErrorCodes.PageLimitReached).WithData("limit", max);
        }
    }

    public virtual async Task EnsureCultureCountAllowedAsync(int cultureCount)
    {
        var max = await ReadLimitAsync(CMSFeatures.MaxLocales);
        if (max > 0 && cultureCount > max)
        {
            throw new BusinessException(CMSErrorCodes.CultureLimitReached).WithData("limit", max);
        }
    }

    /// <summary>
    /// A blank or missing feature value is the same as 0: no page or locale cap, and AI generation off.
    /// </summary>
    protected virtual async Task<int> ReadLimitAsync(string name)
    {
        var raw = await FeatureChecker.GetOrNullAsync(name);
        return int.TryParse(raw, out var value) ? value : 0;
    }

    protected virtual Task<long> GetImageGenerationsThisMonthAsync()
    {
        var now = Clock.Now;
        return PendingActionRepository.GetConfirmedCountSinceAsync(CmsPendingActionKind.GenerateImage, new DateTime(now.Year, now.Month, 1, 0, 0, 0, now.Kind));
    }

    /// <summary>Counts Hooshvare revision sessions; edits within the autosave window merge into one.</summary>
    protected virtual Task<long> GetPageGenerationsTodayAsync()
    {
        return RevisionRepository.GetCountSinceAsync(PageRevisionSource.Hooshvare, Clock.Now.Date);
    }

    protected virtual async Task<long> GetContentPageCountAsync()
    {
        return await PageRepository.GetFilteredCountAsync(new PageListFilter { Kind = PageKind.Page })
               + await PageRepository.GetFilteredCountAsync(new PageListFilter { Kind = PageKind.Post });
    }
}
