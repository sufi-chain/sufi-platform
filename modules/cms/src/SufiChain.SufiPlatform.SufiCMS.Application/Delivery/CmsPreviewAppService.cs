using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.Permissions;
using SufiChain.SufiPlatform.SufiCMS.Site;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCMS.Delivery;

/// <summary>Draft reads for editors; editor element IDs are kept so the preview can drive inline edits.</summary>
[Authorize(CMSPermissions.Pages.Default)]
public class CmsPreviewAppService : SufiApplicationService, ICmsPreviewAppService
{
    protected IPageRepository PageRepository { get; }
    protected CmsSiteSettingsProvider SiteSettingsProvider { get; }
    protected CmsDeliveryBuilder Builder { get; }
    protected CmsSiteIdentityProvider IdentityProvider { get; }

    public CmsPreviewAppService(
        IPageRepository pageRepository,
        CmsSiteSettingsProvider siteSettingsProvider,
        CmsDeliveryBuilder builder,
        CmsSiteIdentityProvider identityProvider)
    {
        PageRepository = pageRepository;
        IdentityProvider = identityProvider;
        SiteSettingsProvider = siteSettingsProvider;
        Builder = builder;
        LocalizationResource = typeof(SufiCMSResource);
        ObjectMapperContext = typeof(SufiCMSApplicationModule);
    }

    public virtual async Task<CmsPublishedPageDto> GetDraftAsync(Guid pageId, string? culture)
    {
        var page = await PageRepository.FindAsync(pageId, includeDetails: true) ?? throw new BusinessException(CMSErrorCodes.PageNotFound);
        var variant = CmsDeliveryBuilder.SelectVariant(page, culture, publishedOnly: false)
                      ?? throw new BusinessException(CMSErrorCodes.PageVariantNotFound).WithData("culture", culture ?? string.Empty);
        return await Builder.BuildPageAsync(page, variant, await SiteSettingsProvider.GetOrCreateAsync(), draft: true, keepEditorIds: true);
    }

    public virtual async Task<CmsPublishedPageDto?> GetDraftBySlugAsync(GetPublishedPageInput input)
    {
        var slug = string.IsNullOrWhiteSpace(input.Slug) ? CMSConsts.HomeSlug : Page.NormalizeSlug(input.Slug);
        var page = await PageRepository.FindBySlugAsync(slug, input.Kind ?? PageKind.Page, includeDetails: true);
        var variant = page == null ? null : CmsDeliveryBuilder.SelectVariant(page, input.Culture, publishedOnly: false);
        return page == null || variant == null
            ? null
            : await Builder.BuildPageAsync(page, variant, await SiteSettingsProvider.GetOrCreateAsync(), draft: true);
    }

    public virtual async Task<CmsSiteDto> GetDraftSiteAsync()
    {
        var site = Builder.BuildSite(await SiteSettingsProvider.GetOrCreateAsync(), null, draft: true);
        site.Identity = await IdentityProvider.GetAsync();
        return site;
    }

    public virtual async Task<string?> GetDraftSiteCssAsync()
    {
        return (await SiteSettingsProvider.GetOrCreateAsync()).DraftCss;
    }

    public virtual async Task<string?> GetDraftSiteJsAsync()
    {
        return (await SiteSettingsProvider.GetOrCreateAsync()).DraftJs;
    }
}
