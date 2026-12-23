using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCMS.Html;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using SufiChain.SufiPlatform.SufiCMS.Permissions;
using SufiChain.SufiPlatform.SufiCMS.Site;
using Volo.Abp;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Data;
using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.SufiCMS.Pages;

[Authorize(CMSPermissions.Pages.Default)]
public class PageAppService : SufiApplicationService, IPageAppService
{
    protected IPageRepository PageRepository { get; }
    protected CmsPageDraftService DraftService { get; }
    protected CmsPagePublisher Publisher { get; }
    protected CmsSiteSettingsProvider SiteSettingsProvider { get; }
    protected CmsSectionEditor SectionEditor { get; }
    protected CmsQuotaService QuotaService { get; }
    protected CmsHtmlSectionImport HtmlSectionImport { get; }
    protected IPermissionChecker PermissionChecker { get; }

    public PageAppService(
        IPageRepository pageRepository,
        CmsPageDraftService draftService,
        CmsPagePublisher publisher,
        CmsSiteSettingsProvider siteSettingsProvider,
        CmsSectionEditor sectionEditor,
        CmsQuotaService quotaService,
        CmsHtmlSectionImport htmlSectionImport,
        IPermissionChecker permissionChecker)
    {
        PageRepository = pageRepository;
        DraftService = draftService;
        Publisher = publisher;
        SiteSettingsProvider = siteSettingsProvider;
        SectionEditor = sectionEditor;
        QuotaService = quotaService;
        HtmlSectionImport = htmlSectionImport;
        PermissionChecker = permissionChecker;
        LocalizationResource = typeof(SufiCMSResource);
        ObjectMapperContext = typeof(SufiCMSApplicationModule);
    }

    public virtual async Task<PagedResultDto<PageListItemDto>> GetListAsync(GetPagesInput input)
    {
        var filter = new PageListFilter
        {
            Kind = input.Kind,
            Status = input.Status,
            ReviewStatus = input.ReviewStatus,
            IsSectionTemplate = input.IsSectionTemplate,
            Text = input.Filter
        };

        var total = await PageRepository.GetFilteredCountAsync(filter);
        var pages = await PageRepository.GetListSummariesAsync(filter, input.Sorting, input.SkipCount, input.MaxResultCount);
        var items = pages.Select(p => CmsPageMapper.ToListItem(p)).ToList();
        foreach (var item in items)
        {
            item.Title = CmsSeedTitles.Localize(L, item.Title);
        }

        return new PagedResultDto<PageListItemDto>(total, items);
    }

    public virtual async Task<CmsPageListDefaultsDto> GetListDefaultsAsync()
    {
        var settings = await SiteSettingsProvider.GetOrCreateAsync();
        return new CmsPageListDefaultsDto
        {
            DefaultCulture = settings.DefaultCulture,
            OnboardingCompleted = settings.OnboardingCompleted,
            EnabledCultures = settings.GetEnabledCultures()
                .Select(name =>
                {
                    string display;
                    try
                    {
                        display = CultureInfo.GetCultureInfo(name).NativeName;
                    }
                    catch (CultureNotFoundException)
                    {
                        display = name;
                    }

                    return new CmsCultureDto
                    {
                        Name = name,
                        DisplayName = display,
                        IsRightToLeft = SiteSettings.IsRightToLeft(name)
                    };
                })
                .ToList()
        };
    }

    public virtual async Task<PageDto> GetAsync(Guid id)
    {
        return CmsPageMapper.ToDto(await GetPageForReadAsync(id));
    }

    [Authorize(CMSPermissions.Pages.Create)]
    public virtual async Task<PageDto> CreateAsync(CreatePageDto input)
    {
        var (page, _) = await InsertDraftAsync(input);
        return CmsPageMapper.ToDto(page);
    }

    /// <summary>
    /// Same insert as <see cref="CreateAsync"/>, including the first draft, without opening another transaction.
    /// </summary>
    [Authorize(CMSPermissions.Pages.Create)]
    public virtual async Task<CreatePageDraftResultDto> CreateWithDraftAsync(CreatePageDto input)
    {
        var (page, saved) = await InsertDraftAsync(input);
        var culture = string.IsNullOrWhiteSpace(input.Culture) ? page.DefaultCulture : input.Culture.Trim();
        var variant = page.FindVariant(culture) ?? page.GetDefaultVariant();
        return new CreatePageDraftResultDto
        {
            Page = CmsPageMapper.ToDto(page),
            Draft = new SavePageDraftResultDto
            {
                Variant = CmsPageMapper.ToVariantDto(page, variant),
                StyleWarnings = saved.StyleIssues.Select(CmsPageMapper.ToDto).ToList(),
                RevisionId = saved.RevisionId
            }
        };
    }

    /// <summary>
    /// Inserts the page and writes the first draft on the entity already in this unit of work.
    /// </summary>
    protected virtual async Task<(Page Page, CmsDraftSaveResult Saved)> InsertDraftAsync(CreatePageDto input)
    {
        await QuotaService.EnsureCanCreatePageAsync(input.Kind);
        var settings = await SiteSettingsProvider.GetOrCreateAsync();
        var culture = string.IsNullOrWhiteSpace(input.Culture) ? settings.DefaultCulture : input.Culture.Trim();
        EnsureCultureEnabled(settings, culture);
        await EnsureSlugAvailableAsync(input.Slug, input.Kind, null);

        var page = new Page(GuidGenerator.Create(), input.Kind, input.Slug, culture, CurrentTenant.Id, CurrentUser.Id);
        page.SetTemplate(input.TemplateId ?? await FindDefaultTemplateIdAsync(input.Kind));
        page.SetSectionTemplate(input.IsSectionTemplate);
        var variant = page.AddVariant(GuidGenerator.Create(), culture, input.Title);
        if (input.Excerpt != null)
        {
            variant.SetSummary(input.Excerpt, null);
        }

        await PageRepository.InsertAsync(page, autoSave: true);

        var html = input.Html;
        if (string.IsNullOrWhiteSpace(html) && input.SectionTemplateIds.Count > 0)
        {
            html = await ComposeFromSectionTemplatesAsync(input.SectionTemplateIds, culture);
        }

        var saved = await DraftService.SaveAsync(page, variant, html ?? string.Empty, input.Css, input.Js, input.Source);
        return (page, saved);
    }

    [Authorize(CMSPermissions.Pages.Edit)]
    public virtual async Task<PageDto> UpdateAsync(Guid id, UpdatePageDto input)
    {
        var page = await GetPageAsync(id);
        DraftService.EnsureNotLockedByOther(page);
        var slugChanges = !string.Equals(Page.NormalizeSlug(input.Slug), page.Slug, StringComparison.Ordinal);
        var templateChanges = input.TemplateId != page.TemplateId;
        var navigationChanges = input.ShowInNavigation != page.ShowInNavigation || input.NavigationOrder != page.NavigationOrder;
        var breadcrumbChanges = input.ShowBreadcrumb != page.ShowBreadcrumb;
        if (page.Status == PageStatus.Published && (slugChanges || templateChanges || navigationChanges || breadcrumbChanges))
        {
            await EnsureCanPublishAsync();
        }

        if (slugChanges)
        {
            await EnsureSlugAvailableAsync(input.Slug, page.Kind, page.Id);
            page.SetSlug(input.Slug);
        }

        page.SetTemplate(input.TemplateId);
        page.SetAuthor(input.AuthorUserId ?? page.AuthorUserId);
        page.SetNavigation(input.ShowInNavigation, input.NavigationOrder);
        page.SetBreadcrumb(input.ShowBreadcrumb);
        page.SetSectionTemplate(input.IsSectionTemplate);
        await PageRepository.UpdateAsync(page, autoSave: true);

        if (page.Status == PageStatus.Published)
        {
            await Publisher.PublishChangedAsync(page);
        }

        return CmsPageMapper.ToDto(page);
    }

    [Authorize(CMSPermissions.Pages.Delete)]
    public virtual async Task DeleteAsync(Guid id)
    {
        var page = await GetPageAsync(id);
        DraftService.EnsureNotLockedByOther(page);
        await Publisher.DeleteAsync(page);
    }

    [Authorize(CMSPermissions.Pages.Edit)]
    public virtual async Task<SavePageDraftResultDto> SaveDraftAsync(Guid id, SavePageDraftDto input)
    {
        using var uow = UnitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
        var (page, variant) = await DraftService.GetVariantAsync(id, input.Culture);
        using (CultureHelper.Use(variant.Culture))
        {
            variant.SetTitle(CmsSeedTitles.Localize(L, input.Title));
        }
        variant.SetSummary(input.Excerpt, input.CoverImageFileId);
        var result = await DraftService.SaveAsync(page, variant, input.Html, input.Css, input.Js, input.Source);

        var saved = new SavePageDraftResultDto
        {
            Variant = CmsPageMapper.ToVariantDto(page, variant),
            StyleWarnings = result.StyleIssues.Select(CmsPageMapper.ToDto).ToList(),
            RevisionId = result.RevisionId
        };
        await uow.CompleteAsync();
        return saved;
    }

    [Authorize(CMSPermissions.Pages.Edit)]
    public virtual async Task<PageVariantDto> UpdateSeoAsync(Guid id, UpdatePageSeoDto input)
    {
        using var uow = UnitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
        var (page, variant) = await DraftService.GetVariantAsync(id, input.Culture);
        DraftService.EnsureNotLockedByOther(page);
        variant.SetSeo(input.MetaTitle, input.MetaDescription, input.OgImageFileId, input.CanonicalUrl, input.NoIndex);
        await PageRepository.UpdateAsync(page, autoSave: true);
        await DraftService.RebuildMediaUsageAsync(page, variant);

        var seo = CmsPageMapper.ToVariantDto(page, variant);
        await uow.CompleteAsync();
        return seo;
    }

    [Authorize(CMSPermissions.Pages.Edit)]
    public virtual async Task<PageDto> AddVariantAsync(Guid id, AddPageVariantDto input)
    {
        var page = await GetPageAsync(id);
        var settings = await SiteSettingsProvider.GetOrCreateAsync();
        EnsureCultureEnabled(settings, input.Culture);

        var source = input.CopyFromCulture == null ? null : page.FindVariant(input.CopyFromCulture);
        var variant = page.AddVariant(GuidGenerator.Create(), input.Culture.Trim(), input.Title ?? source?.Title ?? page.GetDefaultVariant().Title);
        if (source != null)
        {
            variant.SetSummary(source.Excerpt, source.CoverImageFileId);
            variant.MarkTranslatedFrom(source.Culture, CmsPageMapper.DraftHash(source));
        }

        await PageRepository.UpdateAsync(page, autoSave: true);
        var sharedCss = source == null ? null : CmsSharedPageAssets.Share(source.DraftCss, null);
        await DraftService.SaveAsync(page, variant, source?.DraftHtml ?? string.Empty, sharedCss, source?.DraftJs, PageRevisionSource.Manual);
        return CmsPageMapper.ToDto(page);
    }

    [Authorize(CMSPermissions.Pages.Edit)]
    public virtual async Task<PageDto> RemoveVariantAsync(Guid id, string culture)
    {
        var page = await GetPageAsync(id);
        DraftService.EnsureNotLockedByOther(page);
        var wasPublished = page.FindVariant(culture)?.IsPublished == true;
        if (wasPublished)
        {
            await EnsureCanPublishAsync();
        }

        page.RemoveVariant(culture);
        await PageRepository.UpdateAsync(page, autoSave: true);
        if (wasPublished)
        {
            await Publisher.PublishChangedAsync(page, culture);
        }

        return CmsPageMapper.ToDto(page);
    }

    [Authorize(CMSPermissions.Pages.Publish)]
    public virtual async Task<PageDto> PublishAsync(Guid id, PublishPageDto input)
    {
        using var uow = UnitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
        var page = await GetPageAsync(id);
        await EnsureCanPublishAsync();
        await Publisher.PublishAsync(page, input.Culture);
        await uow.CompleteAsync();
        return CmsPageMapper.ToDto(page);
    }

    [Authorize(CMSPermissions.Pages.Publish)]
    public virtual async Task<PageDto> UnpublishAsync(Guid id)
    {
        var page = await GetPageAsync(id);
        await Publisher.UnpublishAsync(page);
        return CmsPageMapper.ToDto(page);
    }

    [Authorize(CMSPermissions.Pages.Publish)]
    public virtual async Task<PageDto> ScheduleAsync(Guid id, SchedulePageDto input)
    {
        var page = await GetPageAsync(id);
        if (input.PublishAt <= Clock.Now)
        {
            Page.EnsureExpiryAfter(Clock.Now, input.ExpiresAt);
            await Publisher.PublishAsync(page, null);
            page.SetExpiry(input.ExpiresAt);
        }
        else
        {
            page.Schedule(input.PublishAt, input.ExpiresAt);
        }

        await PageRepository.UpdateAsync(page, autoSave: true);
        return CmsPageMapper.ToDto(page);
    }

    [Authorize(CMSPermissions.Pages.Publish)]
    public virtual async Task<PageDto> ClearScheduleAsync(Guid id)
    {
        var page = await GetPageAsync(id);
        page.ClearSchedule();
        page.SetExpiry(null);
        await PageRepository.UpdateAsync(page, autoSave: true);
        return CmsPageMapper.ToDto(page);
    }

    [Authorize(CMSPermissions.Pages.Create)]
    public virtual async Task<PageDto> DuplicateAsync(Guid id, DuplicatePageDto input)
    {
        var source = await GetPageAsync(id);
        await QuotaService.EnsureCanCreatePageAsync(source.Kind);
        await EnsureSlugAvailableAsync(input.Slug, source.Kind, null);

        var copy = new Page(GuidGenerator.Create(), source.Kind, input.Slug, source.DefaultCulture, CurrentTenant.Id, CurrentUser.Id);
        copy.SetTemplate(source.TemplateId);
        copy.SetSectionTemplate(source.IsSectionTemplate);
        foreach (var sourceVariant in source.Variants)
        {
            var isDefault = string.Equals(sourceVariant.Culture, source.DefaultCulture, StringComparison.OrdinalIgnoreCase);
            var variant = copy.AddVariant(GuidGenerator.Create(), sourceVariant.Culture, isDefault && input.Title != null ? input.Title : sourceVariant.Title);
            variant.SetSummary(sourceVariant.Excerpt, sourceVariant.CoverImageFileId);
            variant.SetSeo(sourceVariant.MetaTitle, sourceVariant.MetaDescription, sourceVariant.OgImageFileId, null, sourceVariant.NoIndex);
        }

        await PageRepository.InsertAsync(copy, autoSave: true);
        foreach (var variant in copy.Variants.ToList())
        {
            var sourceVariant = source.FindVariant(variant.Culture)!;
            await DraftService.SaveAsync(copy, variant, sourceVariant.DraftHtml, sourceVariant.DraftCss, sourceVariant.DraftJs, PageRevisionSource.Manual);
        }

        return CmsPageMapper.ToDto(copy);
    }

    [Authorize(CMSPermissions.Pages.Create)]
    public virtual async Task<PageDto> SaveAsSectionTemplateAsync(Guid id, SaveAsSectionTemplateDto input)
    {
        var (_, variant) = await DraftService.GetVariantAsync(id, input.Culture);
        var sectionHtml = SectionEditor.GetSection(variant.DraftHtml, input.SectionId)
                          ?? throw new BusinessException(CMSErrorCodes.SectionNotFound).WithData("sectionId", input.SectionId);
        await EnsureSlugAvailableAsync(input.Slug, PageKind.Partial, null);

        var template = new Page(GuidGenerator.Create(), PageKind.Partial, input.Slug, variant.Culture, CurrentTenant.Id, CurrentUser.Id);
        template.SetSectionTemplate(true);
        var templateVariant = template.AddVariant(GuidGenerator.Create(), variant.Culture, input.Title);
        await PageRepository.InsertAsync(template, autoSave: true);
        await DraftService.SaveAsync(template, templateVariant, sectionHtml, null, null, PageRevisionSource.Manual);
        await Publisher.PublishAsync(template, null, checkPermissions: false);
        return CmsPageMapper.ToDto(template);
    }

    [Authorize(CMSPermissions.Pages.Create)]
    public virtual async Task<PageDto> ImportSectionTemplateAsync(ImportSectionTemplateDto input)
    {
        var html = await HtmlSectionImport.PrepareAsync(input.Html);
        var settings = await SiteSettingsProvider.GetOrCreateAsync();
        var culture = string.IsNullOrWhiteSpace(input.Culture) ? settings.DefaultCulture : input.Culture.Trim();
        EnsureCultureEnabled(settings, culture);

        var title = string.IsNullOrWhiteSpace(input.Title) ? TitleFromFileName(input.FileName) : input.Title.Trim();
        if (title.Length > CMSConsts.MaxTitleLength)
        {
            title = title.Substring(0, CMSConsts.MaxTitleLength);
        }

        var slug = await NextAvailablePartialSlugAsync(string.IsNullOrWhiteSpace(input.Slug) ? SlugFromText(title) : input.Slug);
        return await CreateAsync(new CreatePageDto
        {
            Kind = PageKind.Partial,
            Slug = slug,
            Culture = culture,
            Title = title,
            Html = html,
            IsSectionTemplate = true
        });
    }

    public virtual async Task<List<SectionTemplateDto>> GetSectionTemplatesAsync()
    {
        var culture = CultureInfo.CurrentUICulture.Name;
        var templates = await PageRepository.GetFilteredListAsync(new PageListFilter { IsSectionTemplate = true }, "slug");
        return templates.Select(t =>
        {
            var variant = t.FindVariant(culture) ?? t.GetDefaultVariant();
            return new SectionTemplateDto { Id = t.Id, Slug = t.Slug, Title = CmsSeedTitles.Localize(L, variant.Title), Html = variant.DraftHtml };
        }).ToList();
    }

    public virtual async Task<List<PageSectionOutlineDto>> GetOutlineAsync(Guid id, string culture)
    {
        var page = await GetPageForReadAsync(id);
        var variant = page.FindVariant(culture) ?? throw new BusinessException(CMSErrorCodes.PageVariantNotFound).WithData("culture", culture);
        return SectionEditor.GetOutline(variant.DraftHtml).Select(x => new PageSectionOutlineDto
        {
            SectionId = x.SectionId,
            Tag = x.Tag,
            Heading = x.Heading,
            CssClass = x.CssClass,
            Length = x.Length,
            Blocks = x.Blocks
        }).ToList();
    }

    [Authorize(CMSPermissions.Pages.Edit)]
    public virtual async Task<PageEditLockDto> AcquireLockAsync(Guid id, bool takeOver = false)
    {
        var page = await GetPageAsync(id);
        var userId = CurrentUser.GetId();
        var now = Clock.Now;
        var expiresAt = now.AddMinutes(CMSConsts.EditLockMinutes);
        if (takeOver)
        {
            var taken = await PageRepository.TryTakeOverEditLockAsync(id, userId, expiresAt);
            if (taken > 0)
            {
                return new PageEditLockDto { Acquired = true, LockedByUserId = userId, ExpiresAt = expiresAt };
            }

            return new PageEditLockDto { Acquired = false };
        }

        if (page.IsLockedByOther(userId, now))
        {
            return new PageEditLockDto { Acquired = false, LockedByUserId = page.EditLockUserId, ExpiresAt = page.EditLockExpiresAt };
        }

        var updated = await PageRepository.TryAcquireEditLockAsync(id, userId, now, expiresAt);
        if (updated > 0)
        {
            return new PageEditLockDto { Acquired = true, LockedByUserId = userId, ExpiresAt = expiresAt };
        }

        var holder = await PageRepository.FindAsync(id, includeDetails: false);
        return new PageEditLockDto
        {
            Acquired = false,
            LockedByUserId = holder?.EditLockUserId,
            ExpiresAt = holder?.EditLockExpiresAt
        };
    }

    [Authorize(CMSPermissions.Pages.Edit)]
    public virtual async Task ReleaseLockAsync(Guid id)
    {
        var page = await PageRepository.FindAsync(id, includeDetails: false);
        if (page == null || page.EditLockUserId != CurrentUser.Id)
        {
            return;
        }

        EnsureCurrentTenantCanWrite(page);
        await PageRepository.TryReleaseEditLockAsync(id, page.EditLockUserId!.Value);
    }

    /// <summary>
    /// Loads a page for a write. The tenant filter stays on, and a page from another scope is refused.
    /// </summary>
    protected virtual async Task EnsureCanPublishAsync()
    {
        if (!await PermissionChecker.IsGrantedAsync(CMSPermissions.Pages.Publish))
        {
            throw new BusinessException(CMSErrorCodes.PublishPermissionRequired);
        }
    }

    protected virtual async Task<Page> GetPageAsync(Guid id)
    {
        var page = await FindPageAsync(id) ?? throw new BusinessException(CMSErrorCodes.PageNotFound);
        EnsureCurrentTenantCanWrite(page);
        return page;
    }

    /// <summary>
    /// Editor read. A host-owned section template is visible to the current tenant, including drafts.
    /// </summary>
    protected virtual async Task<Page> GetPageForReadAsync(Guid id)
    {
        var page = await FindPageAsync(id);
        if (page == null && CurrentTenantId != null)
        {
            var hostPage = await FindPageIgnoringTenantAsync(id);
            if (hostPage != null && CmsEditorPageLookup.IsHostSectionTemplateForTenant(
                    hostPage.IsSectionTemplate,
                    hostPage.TenantId,
                    hostPage.Variants.Count,
                    CurrentTenantId))
            {
                page = hostPage;
            }
        }

        return page ?? throw new BusinessException(CMSErrorCodes.PageNotFound);
    }

    protected virtual Guid? CurrentTenantId => CurrentTenant.Id;

    protected virtual void EnsureCurrentTenantCanWrite(Page page)
    {
        if (!CmsEditorPageLookup.CanCurrentTenantWrite(page.TenantId, CurrentTenantId))
        {
            throw new BusinessException(CMSErrorCodes.PageNotFound);
        }
    }

    protected virtual Task<Page?> FindPageAsync(Guid id)
    {
        return PageRepository.FindAsync(id, includeDetails: true);
    }

    protected virtual async Task<Page?> FindPageIgnoringTenantAsync(Guid id)
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            return await PageRepository.FindAsync(id, includeDetails: true);
        }
    }

    protected virtual async Task<string> NextAvailablePartialSlugAsync(string slug)
    {
        var normalized = Page.NormalizeSlug(string.IsNullOrWhiteSpace(slug) ? "section" : slug);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            normalized = "section";
        }

        if (normalized.Length > CMSConsts.MaxSlugLength)
        {
            normalized = normalized.Substring(0, CMSConsts.MaxSlugLength).Trim('-');
        }

        var candidate = normalized;
        for (var suffix = 2; suffix < 1000; suffix++)
        {
            var existing = await PageRepository.FindBySlugAsync(candidate, PageKind.Partial, includeDetails: false);
            if (existing == null)
            {
                return candidate;
            }

            var extra = "-" + suffix.ToString(CultureInfo.InvariantCulture);
            var stem = normalized;
            if (stem.Length + extra.Length > CMSConsts.MaxSlugLength)
            {
                stem = stem.Substring(0, CMSConsts.MaxSlugLength - extra.Length).Trim('-');
            }

            candidate = stem + extra;
        }

        throw new BusinessException(CMSErrorCodes.PageSlugAlreadyExists).WithData("slug", normalized);
    }

    protected static string TitleFromFileName(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return "section";
        }

        var name = Path.GetFileNameWithoutExtension(fileName.Trim());
        return string.IsNullOrWhiteSpace(name) ? "section" : name;
    }

    protected static string SlugFromText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "section";
        }

        var builder = new StringBuilder(text.Length);
        var pendingHyphen = false;
        foreach (var character in text.Trim())
        {
            if (char.IsLetterOrDigit(character))
            {
                if (pendingHyphen && builder.Length > 0)
                {
                    builder.Append('-');
                }

                pendingHyphen = false;
                builder.Append(character <= '\u007f' ? char.ToLowerInvariant(character) : character);
            }
            else
            {
                pendingHyphen = true;
            }
        }

        var slug = builder.ToString().Trim('-');
        return string.IsNullOrWhiteSpace(slug) ? "section" : slug;
    }

    protected virtual async Task EnsureSlugAvailableAsync(string slug, PageKind kind, Guid? exceptId)
    {
        var existing = await PageRepository.FindBySlugAsync(slug, kind, includeDetails: false);
        if (existing != null && existing.Id != exceptId)
        {
            throw new BusinessException(CMSErrorCodes.PageSlugAlreadyExists).WithData("slug", Page.NormalizeSlug(slug));
        }
    }

    protected virtual void EnsureCultureEnabled(SiteSettings settings, string culture)
    {
        if (!settings.IsCultureEnabled(culture))
        {
            throw new BusinessException(CMSErrorCodes.CultureNotEnabled).WithData("culture", culture);
        }
    }

    protected virtual async Task<Guid?> FindDefaultTemplateIdAsync(PageKind kind)
    {
        if (kind != PageKind.Post)
        {
            return null;
        }

        return (await PageRepository.FindBySlugAsync(CMSConsts.BlogTemplateSlug, PageKind.Template, includeDetails: false))?.Id;
    }

    protected virtual async Task<string> ComposeFromSectionTemplatesAsync(IEnumerable<Guid> templateIds, string culture)
    {
        var parts = new List<string>();
        foreach (var templateId in templateIds)
        {
            var template = await PageRepository.FindAsync(templateId, includeDetails: true);
            if (template is { IsSectionTemplate: true })
            {
                parts.Add((template.FindVariant(culture) ?? template.GetDefaultVariant()).DraftHtml);
            }
        }

        return string.Join("\n", parts);
    }
}
