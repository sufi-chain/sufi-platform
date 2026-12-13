using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiCMS.Caching;
using SufiChain.SufiPlatform.SufiCMS.Html;
using SufiChain.SufiPlatform.SufiCMS.Media;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.Permissions;
using SufiChain.SufiPlatform.SufiCMS.Seo;
using SufiChain.SufiPlatform.SufiCMS.Site;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Users;
using static SufiChain.SufiPlatform.SufiCMS.PendingActions.CmsPendingActionPayloads;

namespace SufiChain.SufiPlatform.SufiCMS.PendingActions;

public class CmsPendingActionResult
{
    public Guid? FileId { get; set; }
    public string? Url { get; set; }
    public string? RevisedPrompt { get; set; }
    public List<Guid> PageIds { get; set; } = new();
    public Guid? RedirectRuleId { get; set; }

    public bool Published { get; set; }

    public Guid? PendingActionId { get; set; }
}

/// <summary>Runs a confirmed pending action. Permission and quota checks happen before any write.</summary>
public class CmsPendingActionExecutor : ITransientDependency
{
    protected IPermissionChecker PermissionChecker { get; }
    protected CmsQuotaService QuotaService { get; }
    protected CmsMediaImporter MediaImporter { get; }
    protected IFileItemRepository FileItemRepository { get; }
    protected ISufiAIImageService ImageService { get; }
    protected IPageRepository PageRepository { get; }
    protected CmsPageDraftService DraftService { get; }
    protected CmsPagePublisher Publisher { get; }
    protected CmsSectionEditor SectionEditor { get; }
    protected CmsSiteSettingsProvider SiteSettingsProvider { get; }
    protected ISiteSettingsRepository SiteSettingsRepository { get; }
    protected IRedirectRuleRepository RedirectRepository { get; }
    protected IDistributedEventBus EventBus { get; }
    protected IGuidGenerator GuidGenerator { get; }
    protected ICurrentTenant CurrentTenant { get; }
    protected ICurrentUser CurrentUser { get; }
    protected IClock Clock { get; }

    public CmsPendingActionExecutor(
        IPermissionChecker permissionChecker,
        CmsQuotaService quotaService,
        CmsMediaImporter mediaImporter,
        IFileItemRepository fileItemRepository,
        ISufiAIImageService imageService,
        IPageRepository pageRepository,
        CmsPageDraftService draftService,
        CmsPagePublisher publisher,
        CmsSectionEditor sectionEditor,
        CmsSiteSettingsProvider siteSettingsProvider,
        ISiteSettingsRepository siteSettingsRepository,
        IRedirectRuleRepository redirectRepository,
        IDistributedEventBus eventBus,
        IGuidGenerator guidGenerator,
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IClock clock)
    {
        PermissionChecker = permissionChecker;
        QuotaService = quotaService;
        MediaImporter = mediaImporter;
        FileItemRepository = fileItemRepository;
        ImageService = imageService;
        PageRepository = pageRepository;
        DraftService = draftService;
        Publisher = publisher;
        SectionEditor = sectionEditor;
        SiteSettingsProvider = siteSettingsProvider;
        SiteSettingsRepository = siteSettingsRepository;
        RedirectRepository = redirectRepository;
        EventBus = eventBus;
        GuidGenerator = guidGenerator;
        CurrentTenant = currentTenant;
        CurrentUser = currentUser;
        Clock = clock;
    }

    /// <summary>Throws when the current user may not confirm this action right now.</summary>
    public virtual async Task CheckAsync(CmsPendingAction action)
    {
        switch (action.Kind)
        {
            case CmsPendingActionKind.Upload:
            case CmsPendingActionKind.PromoteAttachment:
                await RequireAsync(CMSPermissions.Media.Upload);
                break;
            case CmsPendingActionKind.GenerateImage:
                await RequireAsync(CMSPermissions.Media.Generate);
                await QuotaService.EnsureImageGenerationAllowedAsync();
                var payload = CmsPendingActionManager.ReadPayload<GenerateImage>(action.PayloadJson);
                if (!await ImageService.IsAvailableAsync(payload.WorkspaceName))
                {
                    throw new BusinessException(CMSErrorCodes.AiCapabilityNotAvailable);
                }
                break;
            case CmsPendingActionKind.StyleChange:
                var style = CmsPendingActionManager.ReadPayload<StyleChange>(action.PayloadJson);
                await RequireAsync(style.AppliesToPage
                    ? CMSPermissions.Pages.Edit
                    : CMSPermissions.SiteSettings.EditDesignSystem);
                break;
            case CmsPendingActionKind.SiteDraft:
            case CmsPendingActionKind.ImportSite:
                await RequireAsync(CMSPermissions.Pages.Create);
                await QuotaService.EnsurePageGenerationAllowedAsync();
                if (action.Kind == CmsPendingActionKind.ImportSite)
                {
                    await RequireAsync(CMSPermissions.Media.Upload);
                }
                break;
            case CmsPendingActionKind.Redirect:
                await RequireAsync(CMSPermissions.Seo.ManageRedirects);
                break;
            case CmsPendingActionKind.SectionPatch:
                await RequireAsync(CMSPermissions.Pages.Edit);
                await QuotaService.EnsurePageGenerationAllowedAsync();
                break;
            case CmsPendingActionKind.PublishPage:
                await RequireAsync(CMSPermissions.Pages.Publish);
                break;
        }

        if (action.Kind != CmsPendingActionKind.PublishPage
            && action.PageId.HasValue
            && !string.IsNullOrWhiteSpace(action.Culture))
        {
            await RequireAsync(CMSPermissions.Pages.Edit);
        }
    }

    public virtual Task<CmsPendingActionResult> ExecuteAsync(CmsPendingAction action, Guid? uploadedFileId)
    {
        return action.Kind switch
        {
            CmsPendingActionKind.Upload => ExecuteUploadAsync(action, uploadedFileId),
            CmsPendingActionKind.GenerateImage => ExecuteGenerateImageAsync(action),
            CmsPendingActionKind.PromoteAttachment => ExecutePromoteAsync(action),
            CmsPendingActionKind.StyleChange => ExecuteStyleChangeAsync(action),
            CmsPendingActionKind.SiteDraft => ExecuteSiteDraftAsync(CmsPendingActionManager.ReadPayload<SiteDraft>(action.PayloadJson)),
            CmsPendingActionKind.ImportSite => ExecuteImportAsync(action),
            CmsPendingActionKind.Redirect => ExecuteRedirectAsync(action),
            CmsPendingActionKind.SectionPatch => ExecuteSectionPatchAsync(action),
            CmsPendingActionKind.PublishPage => ExecutePublishPageAsync(action),
            _ => throw new BusinessException(CMSErrorCodes.PendingActionNotPending)
        };
    }

    protected virtual async Task<CmsPendingActionResult> ExecutePublishPageAsync(CmsPendingAction action)
    {
        var payload = CmsPendingActionManager.ReadPayload<PublishPage>(action.PayloadJson);
        var pageId = action.PageId ?? payload.PageId;
        var culture = string.IsNullOrWhiteSpace(action.Culture) ? payload.Culture : action.Culture;
        var page = await PageRepository.GetAsync(pageId);
        await Publisher.PublishAsync(page, culture, checkPermissions: true);
        return new CmsPendingActionResult { Published = true, PendingActionId = action.Id };
    }

    protected virtual async Task<CmsPendingActionResult> ExecuteUploadAsync(CmsPendingAction action, Guid? uploadedFileId)
    {
        var payload = CmsPendingActionManager.ReadPayload<Upload>(action.PayloadJson);
        var file = uploadedFileId.HasValue ? await FileItemRepository.FindAsync(uploadedFileId.Value) : null;
        if (file == null || !string.Equals(file.StructureKey, CMSConsts.MediaStructureKey, StringComparison.Ordinal))
        {
            throw new BusinessException(CMSErrorCodes.MediaFileNotFound);
        }

        var url = CmsUrls.Media(file.Id, file.OriginalName ?? file.Name);
        await PatchTargetAsync(action, payload.TargetElementId, url, file.Alt);
        return new CmsPendingActionResult { FileId = file.Id, Url = url };
    }

    protected virtual async Task<CmsPendingActionResult> ExecuteGenerateImageAsync(CmsPendingAction action)
    {
        var payload = CmsPendingActionManager.ReadPayload<GenerateImage>(action.PayloadJson);
        var image = await ImageService.GenerateAsync(new SufiAIImageGenerationRequest
        {
            WorkspaceName = payload.WorkspaceName,
            Prompt = payload.Prompt,
            Size = payload.Size,
            OutputFormat = "webp"
        });

        var extension = image.MimeType switch { "image/jpeg" => ".jpg", "image/webp" => ".webp", _ => ".png" };
        var reference = await MediaImporter.ImportBytesAsync(
            image.ImageData,
            "generated-" + Clock.Now.ToString("yyyyMMdd-HHmmss") + extension,
            image.MimeType,
            string.IsNullOrWhiteSpace(payload.FolderPath) ? CMSConsts.MediaGeneratedFolder : payload.FolderPath,
            payload.Alt);

        var url = CmsUrls.Media(reference.Id, reference.FileName);
        await PatchTargetAsync(action, payload.TargetElementId, url, payload.Alt);
        return new CmsPendingActionResult { FileId = reference.Id, Url = url, RevisedPrompt = image.RevisedPrompt };
    }

    protected virtual async Task<CmsPendingActionResult> ExecutePromoteAsync(CmsPendingAction action)
    {
        var payload = CmsPendingActionManager.ReadPayload<PromoteAttachment>(action.PayloadJson);
        var reference = await MediaImporter.PromoteAsync(payload.AttachmentFileId, payload.FolderPath, payload.Alt);
        var url = CmsUrls.Media(reference.Id, reference.FileName);
        await PatchTargetAsync(action, payload.TargetElementId, url, payload.Alt);
        return new CmsPendingActionResult { FileId = reference.Id, Url = url };
    }

    protected virtual async Task<CmsPendingActionResult> ExecuteStyleChangeAsync(CmsPendingAction action)
    {
        var payload = CmsPendingActionManager.ReadPayload<StyleChange>(action.PayloadJson);
        if (payload.AppliesToPage)
        {
            await ApplyPageStyleAsync(action, payload);
            return new CmsPendingActionResult();
        }

        await ApplyDesignAsync(payload.DesignTokens, null, payload.Css, replaceCss: true);
        return new CmsPendingActionResult();
    }

    /// <summary>Writes the confirmed section HTML onto the page draft.</summary>
    protected virtual async Task<CmsPendingActionResult> ExecuteSectionPatchAsync(CmsPendingAction action)
    {
        if (!action.PageId.HasValue || string.IsNullOrWhiteSpace(action.Culture))
        {
            throw new BusinessException(CMSErrorCodes.PageNotFound);
        }

        var payload = CmsPendingActionManager.ReadPayload<SectionPatch>(action.PayloadJson);
        var (page, variant) = await DraftService.GetVariantAsync(action.PageId.Value, action.Culture!);
        await DraftService.SaveHtmlAsync(page, variant, payload.Html, PageRevisionSource.Hooshvare);
        return new CmsPendingActionResult();
    }

    /// <summary>
    /// Writes the confirmed stylesheet onto the page draft and copies that authored sheet onto the other languages.
    /// <c>@font-face</c>, font, direction, and physical left/right stay in the copy. The site stylesheet is left unchanged.
    /// </summary>
    protected virtual async Task ApplyPageStyleAsync(CmsPendingAction action, StyleChange payload)
    {
        if (!action.PageId.HasValue || string.IsNullOrWhiteSpace(action.Culture))
        {
            throw new BusinessException(CMSErrorCodes.PageStyleRequiresPage);
        }

        var settings = await SiteSettingsProvider.GetOrCreateAsync();
        if (!settings.AllowPageLevelStyles && await PermissionChecker.IsGrantedAsync(CMSPermissions.SiteSettings.EditDesignSystem))
        {
            settings.SetDesignSystem(settings.DesignTokens, settings.DesignNotes, allowPageLevelStyles: true);
            await SiteSettingsRepository.UpdateAsync(settings, autoSave: true);
        }

        var (page, variant) = await DraftService.GetVariantAsync(action.PageId.Value, action.Culture!);
        await DraftService.SaveAsync(
            page,
            variant,
            variant.DraftHtml,
            payload.Css,
            variant.DraftJs,
            PageRevisionSource.Hooshvare,
            userConfirmedNewStyles: true);
    }

    protected virtual async Task<CmsPendingActionResult> ExecuteSiteDraftAsync(SiteDraft payload)
    {
        if (payload.DesignTokens != null || payload.DesignNotes != null || !string.IsNullOrWhiteSpace(payload.Css))
        {
            await RequireAsync(CMSPermissions.SiteSettings.EditDesignSystem);
            await ApplyDesignAsync(payload.DesignTokens, payload.DesignNotes, payload.Css);
        }

        var result = new CmsPendingActionResult();
        var settings = await SiteSettingsProvider.GetOrCreateAsync();
        foreach (var draft in payload.Pages.Where(p => !string.IsNullOrWhiteSpace(p.Slug)))
        {
            var page = await PageRepository.FindBySlugAsync(draft.Slug, draft.Kind, includeDetails: true);
            if (page == null)
            {
                await QuotaService.EnsureCanCreatePageAsync(draft.Kind);
                page = new Page(GuidGenerator.Create(), draft.Kind, draft.Slug, settings.DefaultCulture, CurrentTenant.Id, CurrentUser.Id);
                page.AddVariant(GuidGenerator.Create(), settings.DefaultCulture, string.IsNullOrWhiteSpace(draft.Title) ? draft.Slug : draft.Title);
                await PageRepository.InsertAsync(page, autoSave: true);
            }

            var variant = page.FindVariant(settings.DefaultCulture) ?? page.GetDefaultVariant();
            if (!string.IsNullOrWhiteSpace(draft.Title))
            {
                variant.SetTitle(draft.Title);
            }

            // The user confirmed this draft (including any new styles it proposes).
            await DraftService.SaveAsync(page, variant, draft.Html, draft.Css, variant.DraftJs, PageRevisionSource.Hooshvare, userConfirmedNewStyles: true);
            result.PageIds.Add(page.Id);
        }

        return result;
    }

    protected virtual async Task<CmsPendingActionResult> ExecuteImportAsync(CmsPendingAction action)
    {
        var payload = CmsPendingActionManager.ReadPayload<ImportSite>(action.PayloadJson);
        var replacements = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var imageUrl in payload.ImageUrls.Distinct().Take(100))
        {
            try
            {
                var reference = await MediaImporter.DownloadAsync(imageUrl, CMSConsts.MediaUploadsFolder, null);
                replacements[imageUrl] = CmsUrls.Media(reference.Id, reference.FileName);
            }
            catch (Exception ex) when (ex is HttpRequestException or BusinessException or TaskCanceledException)
            {
                // Unreachable or disallowed images keep their original URL; the page still imports.
            }
        }

        foreach (var page in payload.Pages)
        {
            foreach (var (from, to) in replacements)
            {
                page.Html = page.Html.Replace(from, to, StringComparison.Ordinal);
            }
        }

        return await ExecuteSiteDraftAsync(new SiteDraft { Pages = payload.Pages });
    }

    protected virtual async Task<CmsPendingActionResult> ExecuteRedirectAsync(CmsPendingAction action)
    {
        var payload = CmsPendingActionManager.ReadPayload<Redirect>(action.PayloadJson);
        var rule = await RedirectRepository.FindByFromPathAsync(payload.FromPath, CurrentTenant.Id);
        if (rule == null)
        {
            rule = new RedirectRule(GuidGenerator.Create(), payload.FromPath, payload.ToPath, payload.Type, CurrentTenant.Id);
            rule.Activate();
            await RedirectRepository.InsertAsync(rule, autoSave: true);
        }
        else
        {
            rule.SetTarget(payload.ToPath, payload.Type);
            rule.Activate();
            await RedirectRepository.UpdateAsync(rule, autoSave: true);
        }

        await EventBus.PublishAsync(new SufiCMSContentChangedEto
        {
            Id = GuidGenerator.Create(),
            TenantId = CurrentTenant.Id,
            OccurredAt = Clock.Now,
            Buckets = new List<string> { CMSCacheBuckets.Seo, CMSCacheBuckets.Redirect(payload.FromPath) }
        });
        return new CmsPendingActionResult { RedirectRuleId = rule.Id };
    }

    /// <param name="replaceCss">
    /// True replaces the site stylesheet (a <see cref="StyleChange"/> carries the full reviewed stylesheet);
    /// false appends, used by site drafts.
    /// </param>
    protected virtual async Task ApplyDesignAsync(string? designTokens, string? designNotes, string? css, bool replaceCss = false)
    {
        var settings = await SiteSettingsProvider.GetOrCreateAsync();
        if (designTokens != null || designNotes != null)
        {
            CmsStyleGuard.ReadTokenNames(designTokens);
            settings.SetDesignSystem(designTokens ?? settings.DesignTokens, designNotes ?? settings.DesignNotes, settings.AllowPageLevelStyles);
        }

        if (css != null && (replaceCss || !string.IsNullOrWhiteSpace(css)))
        {
            var merged = replaceCss || string.IsNullOrWhiteSpace(settings.DraftCss)
                ? css.Trim()
                : settings.DraftCss!.TrimEnd() + "\n\n" + css.Trim();
            settings.SetDraftAssets(merged, settings.DraftJs);
            await DraftService.RecordRevisionAsync(null, CmsPageDraftService.SiteRevisionCulture, string.Empty, settings.DraftCss, settings.DraftJs, PageRevisionSource.Hooshvare);
        }

        await SiteSettingsRepository.UpdateAsync(settings, autoSave: true);
        await Publisher.PublishSiteChangedAsync();
    }

    protected virtual async Task PatchTargetAsync(CmsPendingAction action, string? elementId, string url, string? alt)
    {
        if (string.IsNullOrWhiteSpace(elementId) || !action.PageId.HasValue || string.IsNullOrWhiteSpace(action.Culture))
        {
            return;
        }

        var (page, variant) = await DraftService.GetVariantAsync(action.PageId.Value, action.Culture!);
        var html = SectionEditor.PatchImage(variant.DraftHtml, elementId!, url, alt);
        await DraftService.SaveHtmlAsync(page, variant, html, PageRevisionSource.Hooshvare);
    }

    protected virtual async Task RequireAsync(string permission)
    {
        if (!await PermissionChecker.IsGrantedAsync(permission))
        {
            throw new AbpAuthorizationException(code: AbpAuthorizationErrorCodes.GivenPolicyHasNotGrantedWithPolicyName)
                .WithData("PolicyName", permission);
        }
    }
}
