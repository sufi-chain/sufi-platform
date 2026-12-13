using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.SufiCMS.Html;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using SufiChain.SufiPlatform.SufiCMS.Permissions;
using SufiChain.SufiPlatform.SufiCMS.Site;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCMS.Pages;

[Authorize(CMSPermissions.Pages.Default)]
public class PageRevisionAppService : SufiApplicationService, IPageRevisionAppService
{
    protected IPageRevisionRepository RevisionRepository { get; }
    protected CmsPageDraftService DraftService { get; }
    protected CmsSiteSettingsProvider SiteSettingsProvider { get; }
    protected ISiteSettingsRepository SiteSettingsRepository { get; }

    public PageRevisionAppService(
        IPageRevisionRepository revisionRepository,
        CmsPageDraftService draftService,
        CmsSiteSettingsProvider siteSettingsProvider,
        ISiteSettingsRepository siteSettingsRepository)
    {
        RevisionRepository = revisionRepository;
        DraftService = draftService;
        SiteSettingsProvider = siteSettingsProvider;
        SiteSettingsRepository = siteSettingsRepository;
        LocalizationResource = typeof(SufiCMSResource);
        ObjectMapperContext = typeof(SufiCMSApplicationModule);
    }

    public virtual async Task<List<PageRevisionDto>> GetListAsync(GetPageRevisionsInput input)
    {
        var culture = input.PageId.HasValue ? input.Culture : CmsPageDraftService.SiteRevisionCulture;
        var take = Math.Clamp(input.MaxResultCount, 1, CMSConsts.MaxRevisionsPerVariant);
        var revisions = await RevisionRepository.GetListByPageAsync(input.PageId, culture, take);
        if (!input.PageId.HasValue && SiteRevisionBaseline.ShouldRecord(revisions.Count))
        {
            var settings = await SiteSettingsProvider.GetOrCreateAsync();
            await DraftService.RecordRevisionAsync(
                null,
                culture,
                string.Empty,
                settings.DraftCss,
                settings.DraftJs,
                PageRevisionSource.Manual,
                allowMerge: false);
            revisions = await RevisionRepository.GetListByPageAsync(input.PageId, culture, take);
        }

        return revisions.Select(r => Map<PageRevisionDto>(r)).ToList();
    }

    public virtual async Task<PageRevisionDetailDto> GetAsync(Guid id)
    {
        var revision = await GetRevisionAsync(id);
        var dto = Map<PageRevisionDetailDto>(revision);
        dto.Html = revision.Html;
        dto.Css = revision.Css;
        dto.Js = revision.Js;
        return dto;
    }

    public virtual async Task RestoreAsync(Guid id)
    {
        var revision = await GetRevisionAsync(id);
        if (revision.PageId.HasValue)
        {
            await CheckPolicyAsync(CMSPermissions.Pages.Edit);
            var (page, variant) = await DraftService.GetVariantAsync(revision.PageId.Value, revision.Culture);
            await DraftService.SaveAsync(page, variant, revision.Html, revision.Css, revision.Js, PageRevisionSource.Manual);
            return;
        }

        await CheckPolicyAsync(CMSPermissions.SiteSettings.EditDesignSystem);
        var settings = await SiteSettingsProvider.GetOrCreateAsync();
        await DraftService.EnsureScriptPermissionAsync(settings.DraftJs, revision.Js);
        settings.SetDraftAssets(revision.Css, revision.Js);
        await SiteSettingsRepository.UpdateAsync(settings, autoSave: true);
        await DraftService.RecordRevisionAsync(null, CmsPageDraftService.SiteRevisionCulture, string.Empty, revision.Css, revision.Js, PageRevisionSource.Manual);
    }

    protected virtual async Task<PageRevision> GetRevisionAsync(Guid id)
    {
        return await RevisionRepository.FindAsync(id) ?? throw new BusinessException(CMSErrorCodes.RevisionNotFound);
    }

    protected static T Map<T>(PageRevision revision) where T : PageRevisionDto, new() => new()
    {
        Id = revision.Id,
        PageId = revision.PageId,
        Culture = revision.Culture,
        Source = revision.Source,
        CreationTime = revision.CreationTime,
        LastSavedAt = revision.LastSavedAt,
        CreatorId = revision.CreatorId,
        HtmlLength = revision.Html.Length
    };
}

[Authorize(CMSPermissions.Pages.Edit)]
public class CmsInlineEditAppService : SufiApplicationService, ICmsInlineEditAppService
{
    protected CmsPageDraftService DraftService { get; }
    protected CmsSectionEditor SectionEditor { get; }
    protected IPageRepository PageRepository { get; }
    protected IFileItemRepository FileItemRepository { get; }
    protected CmsQuotaService QuotaService { get; }

    public CmsInlineEditAppService(
        CmsPageDraftService draftService,
        CmsSectionEditor sectionEditor,
        IPageRepository pageRepository,
        IFileItemRepository fileItemRepository,
        CmsQuotaService quotaService)
    {
        DraftService = draftService;
        SectionEditor = sectionEditor;
        PageRepository = pageRepository;
        FileItemRepository = fileItemRepository;
        QuotaService = quotaService;
        LocalizationResource = typeof(SufiCMSResource);
        ObjectMapperContext = typeof(SufiCMSApplicationModule);
    }

    public virtual async Task<InlineEditResultDto> PatchElementAsync(PatchElementDto input)
    {
        var (page, variant) = await DraftService.GetVariantAsync(input.PageId, input.Culture);
        var html = SectionEditor.PatchElement(variant.DraftHtml, input.ElementId, input.InnerHtml);
        return ToResult(await DraftService.SaveHtmlAsync(page, variant, html, PageRevisionSource.Inline));
    }

    public virtual async Task<InlineEditResultDto> PatchImageAsync(PatchImageDto input)
    {
        var (page, variant) = await DraftService.GetVariantAsync(input.PageId, input.Culture);
        string? src = null;
        var alt = input.Alt;
        if (input.FileId.HasValue)
        {
            var file = await FileItemRepository.FindAsync(input.FileId.Value);
            if (file == null || !string.Equals(file.StructureKey, CMSConsts.MediaStructureKey, StringComparison.Ordinal))
            {
                throw new BusinessException(CMSErrorCodes.MediaFileNotFound);
            }

            src = CmsUrls.Media(file.Id, file.OriginalName ?? file.Name);
            alt ??= file.Alt;
        }

        var html = SectionEditor.PatchImage(variant.DraftHtml, input.ElementId, src, alt);
        return ToResult(await DraftService.SaveHtmlAsync(page, variant, html, PageRevisionSource.Inline));
    }

    public virtual async Task<InlineEditResultDto> SectionActionAsync(SectionActionDto input)
    {
        var (page, variant) = await DraftService.GetVariantAsync(input.PageId, input.Culture);
        string? templateHtml = null;
        if (input.Action == CmsSectionActionType.InsertFromTemplate)
        {
            var template = input.TemplatePageId.HasValue ? await PageRepository.FindAsync(input.TemplatePageId.Value, includeDetails: true) : null;
            if (template is not { IsSectionTemplate: true })
            {
                throw new BusinessException(CMSErrorCodes.PageNotFound);
            }

            templateHtml = (template.FindVariant(input.Culture) ?? template.GetDefaultVariant()).DraftHtml;
        }

        var html = SectionEditor.ApplySectionAction(variant.DraftHtml, input.SectionId, input.Action, templateHtml);
        return ToResult(await DraftService.SaveHtmlAsync(page, variant, html, PageRevisionSource.Inline));
    }

    public virtual async Task<InlineEditResultDto> PatchSectionAsync(PatchSectionDto input)
    {
        if (input.Source == PageRevisionSource.Hooshvare)
        {
            await QuotaService.EnsurePageGenerationAllowedAsync();
        }

        var (page, variant) = await DraftService.GetVariantAsync(input.PageId, input.Culture);
        var html = string.IsNullOrWhiteSpace(input.SectionId)
            ? SectionEditor.InsertSection(variant.DraftHtml, input.AfterSectionId, input.Html)
            : SectionEditor.ReplaceSection(variant.DraftHtml, input.SectionId!, input.Html);
        return ToResult(await DraftService.SaveHtmlAsync(page, variant, html, input.Source));
    }

    protected static InlineEditResultDto ToResult(CmsDraftSaveResult result) => new()
    {
        Html = result.Variant.DraftHtml,
        DraftUpdatedAt = result.Variant.DraftUpdatedAt,
        StyleWarnings = result.StyleIssues.Select(CmsPageMapper.ToDto).ToList()
    };
}

[Authorize(CMSPermissions.Pages.Default)]
public class CmsReviewAppService : SufiApplicationService, ICmsReviewAppService
{
    protected IPageRepository PageRepository { get; }
    protected CmsPageDraftService DraftService { get; }

    public CmsReviewAppService(IPageRepository pageRepository, CmsPageDraftService draftService)
    {
        PageRepository = pageRepository;
        DraftService = draftService;
        LocalizationResource = typeof(SufiCMSResource);
        ObjectMapperContext = typeof(SufiCMSApplicationModule);
    }

    public virtual async Task<List<PageReviewItemDto>> GetQueueAsync()
    {
        var pages = await PageRepository.GetFilteredListAsync(new PageListFilter { ReviewStatus = PageReviewStatus.InReview });
        return pages
            .SelectMany(p => p.Variants
                .Where(v => v.ReviewStatus == PageReviewStatus.InReview)
                .Select(v => new PageReviewItemDto
                {
                    PageId = p.Id,
                    Kind = p.Kind,
                    Slug = p.Slug,
                    Culture = v.Culture,
                    Title = v.Title,
                    ReviewStatus = v.ReviewStatus,
                    ReviewNote = v.ReviewNote,
                    DraftUpdatedAt = v.DraftUpdatedAt
                }))
            .OrderBy(x => x.DraftUpdatedAt)
            .ToList();
    }

    [Authorize(CMSPermissions.Pages.Edit)]
    public virtual Task RequestReviewAsync(PageReviewActionDto input) => ChangeAsync(input, v => v.RequestReview(input.Note));

    [Authorize(CMSPermissions.Pages.Review)]
    public virtual Task ApproveAsync(PageReviewActionDto input) => ChangeAsync(input, v => v.Approve(input.Note));

    [Authorize(CMSPermissions.Pages.Review)]
    public virtual Task RequestChangesAsync(PageReviewActionDto input) => ChangeAsync(input, v => v.RequestChanges(input.Note ?? string.Empty));

    protected virtual async Task ChangeAsync(PageReviewActionDto input, Action<PageVariant> change)
    {
        var (page, variant) = await DraftService.GetVariantAsync(input.PageId, input.Culture);
        change(variant);
        await PageRepository.UpdateAsync(page, autoSave: true);
    }
}

[Authorize(CMSPermissions.Pages.Edit)]
public class CmsPreviewShareAppService : SufiApplicationService, ICmsPreviewShareAppService
{
    protected ICmsPreviewShareTokenRepository TokenRepository { get; }
    protected CmsPageDraftService DraftService { get; }
    protected CmsSiteSettingsProvider SiteSettingsProvider { get; }
    protected IConfiguration Configuration { get; }

    public CmsPreviewShareAppService(
        ICmsPreviewShareTokenRepository tokenRepository,
        CmsPageDraftService draftService,
        CmsSiteSettingsProvider siteSettingsProvider,
        IConfiguration configuration)
    {
        TokenRepository = tokenRepository;
        DraftService = draftService;
        SiteSettingsProvider = siteSettingsProvider;
        Configuration = configuration;
        LocalizationResource = typeof(SufiCMSResource);
        ObjectMapperContext = typeof(SufiCMSApplicationModule);
    }

    public virtual async Task<PreviewShareLinkDto> CreateAsync(CreatePreviewShareDto input)
    {
        var (page, variant) = await DraftService.GetVariantAsync(input.PageId, input.Culture);
        var settings = await SiteSettingsProvider.GetOrCreateAsync();
        var token = Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var expiresAt = Clock.Now.AddHours(settings.SharePreviewTtlHours);

        await TokenRepository.InsertAsync(
            new CmsPreviewShareToken(GuidGenerator.Create(), page.Id, variant.Culture, HashToken(token), expiresAt, CurrentTenant.Id),
            autoSave: true);

        return new PreviewShareLinkDto
        {
            Token = token,
            Url = CmsPreviewShareUrl.OnPublicOrigin(
                CmsUrls.PreviewSharePath + token,
                settings.GetPublicHosts(),
                Configuration["App:PublicHostUrl"] ?? Configuration["OpenIddict:Applications:SufiPlatform_PublicHost:RootUrl"]),
            ExpiresAt = expiresAt
        };
    }

    public virtual async Task RevokeAllAsync(Guid pageId)
    {
        var now = Clock.Now;
        var tokens = await TokenRepository.GetListAsync(x => x.PageId == pageId && x.ExpiresAt > now);
        foreach (var token in tokens)
        {
            token.Revoke(now);
        }

        await TokenRepository.UpdateManyAsync(tokens, autoSave: true);
    }

    public static string HashToken(string token) => CmsHtml.Hash(token);

    private static string Base64UrlEncode(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
