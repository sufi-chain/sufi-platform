using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCMS;
using SufiChain.SufiPlatform.SufiCMS.Html;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.Permissions;
using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.SufiCMS.Site;

/// <summary>
/// Per-culture title and description for the public blog index. Values live on the blog page variants,
/// so no extra column is required. Saving publishes the metadata onto the live page.
/// </summary>
[Authorize(CMSPermissions.SiteSettings.Default)]
public class BlogIndexAppService : SufiApplicationService, IBlogIndexAppService
{
    protected IPageRepository PageRepository { get; }
    protected CmsSiteSettingsProvider SiteSettingsProvider { get; }
    protected CmsPagePublisher Publisher { get; }
    protected CmsQuotaService QuotaService { get; }
    protected CmsHtmlAnnotator Annotator { get; }
    protected CmsPageDraftService DraftService { get; }

    public BlogIndexAppService(
        IPageRepository pageRepository,
        CmsSiteSettingsProvider siteSettingsProvider,
        CmsPagePublisher publisher,
        CmsQuotaService quotaService,
        CmsHtmlAnnotator annotator,
        CmsPageDraftService draftService)
    {
        PageRepository = pageRepository;
        SiteSettingsProvider = siteSettingsProvider;
        Publisher = publisher;
        QuotaService = quotaService;
        Annotator = annotator;
        DraftService = draftService;
        LocalizationResource = typeof(SufiCMSResource);
    }

    public virtual async Task<List<BlogIndexCultureDto>> GetAsync()
    {
        var settings = await SiteSettingsProvider.GetOrCreateAsync();
        var page = await PageRepository.FindBySlugAsync(CMSConsts.BlogSlug, PageKind.Page, includeDetails: true);
        return CulturesOf(settings).Select(culture => ToDto(page?.FindVariant(culture), culture)).ToList();
    }

    public virtual async Task<List<BlogIndexCultureDto>> UpdateAsync(UpdateBlogIndexDto input)
    {
        var settings = await SiteSettingsProvider.GetOrCreateAsync();
        var enabled = CulturesOf(settings);
        var page = await PageRepository.FindBySlugAsync(CMSConsts.BlogSlug, PageKind.Page, includeDetails: true);
        var created = false;
        if (page == null)
        {
            await QuotaService.EnsureCanCreatePageAsync(PageKind.Page);
            var defaultCulture = string.IsNullOrWhiteSpace(settings.DefaultCulture) ? enabled[0] : settings.DefaultCulture;
            page = new Page(GuidGenerator.Create(), PageKind.Page, CMSConsts.BlogSlug, defaultCulture, CurrentTenant.Id, CurrentUser.Id);
            var template = await PageRepository.FindBySlugAsync(CMSConsts.BlogTemplateSlug, PageKind.Template, includeDetails: false);
            if (template != null)
            {
                page.SetTemplate(template.Id);
            }

            created = true;
        }

        DraftService.EnsureNotLockedByOther(page);
        var changed = created;
        foreach (var item in input.Cultures ?? new List<BlogIndexCultureDto>())
        {
            var culture = enabled.FirstOrDefault(name => string.Equals(name, item.Culture, StringComparison.OrdinalIgnoreCase));
            if (culture == null || string.IsNullOrWhiteSpace(item.Title) || string.IsNullOrWhiteSpace(item.Description))
            {
                continue;
            }

            var variant = page.FindVariant(culture) ?? page.AddVariant(GuidGenerator.Create(), culture, item.Title.Trim());
            if (string.IsNullOrWhiteSpace(variant.DraftHtml))
            {
                variant.SetDraftHtml(Annotator.Annotate(CmsSeedResources.Read("blog.html", culture)), Clock.Now);
            }

            variant.SetTitle(item.Title);
            variant.SetSeo(item.Title, item.Description, variant.OgImageFileId, variant.CanonicalUrl, variant.NoIndex);
            if (!variant.IsPublished || string.IsNullOrWhiteSpace(variant.PublishedHtml))
            {
                page.Publish(Clock.Now, current => CmsHtml.Hash(current.DraftHtml, current.DraftCss, current.DraftJs), culture);
            }
            else
            {
                variant.PublishMetadata();
            }

            changed = true;
        }

        if (changed)
        {
            if (created)
            {
                await PageRepository.InsertAsync(page, autoSave: true);
            }
            else
            {
                await PageRepository.UpdateAsync(page, autoSave: true);
            }

            await Publisher.PublishChangedAsync(page);
        }

        return CulturesOf(settings).Select(culture => ToDto(page.FindVariant(culture), culture)).ToList();
    }

    protected virtual IReadOnlyList<string> CulturesOf(SiteSettings settings)
    {
        var cultures = settings.GetEnabledCultures();
        if (cultures.Count > 0)
        {
            return cultures;
        }

        return new[] { string.IsNullOrWhiteSpace(settings.DefaultCulture) ? "en" : settings.DefaultCulture };
    }

    protected virtual BlogIndexCultureDto ToDto(PageVariant? variant, string culture)
    {
        using (CultureHelper.Use(culture, culture))
        {
            var metaTitle = variant == null
                ? null
                : variant.IsPublished
                    ? variant.PublishedMetaTitle ?? variant.MetaTitle
                    : variant.MetaTitle;
            var title = variant == null
                ? null
                : variant.IsPublished
                    ? variant.PublishedTitle ?? variant.Title
                    : variant.Title;
            var description = variant == null
                ? null
                : variant.IsPublished
                    ? variant.PublishedMetaDescription ?? variant.MetaDescription
                    : variant.MetaDescription;
            if (!string.IsNullOrWhiteSpace(metaTitle))
            {
                title = metaTitle;
            }
            else if (CmsBlogIndex.IsGenericTitle(title))
            {
                title = Text("Public:Blog:MetaTitle", title);
            }

            if (string.IsNullOrWhiteSpace(description))
            {
                description = Text("Public:Blog:MetaDescription", description);
            }

            return new BlogIndexCultureDto
            {
                Culture = culture,
                Title = title ?? string.Empty,
                Description = description ?? string.Empty
            };
        }
    }

    protected virtual string? Text(string key, string? fallback)
    {
        var localized = L[key];
        if (localized.ResourceNotFound || string.IsNullOrWhiteSpace(localized.Value) || string.Equals(localized.Value, key, StringComparison.Ordinal))
        {
            return string.IsNullOrWhiteSpace(fallback) ? null : fallback;
        }

        return localized.Value;
    }
}
