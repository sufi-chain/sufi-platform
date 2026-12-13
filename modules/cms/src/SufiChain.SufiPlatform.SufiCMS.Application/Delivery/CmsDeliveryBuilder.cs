using System.Globalization;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.SufiCMS;
using SufiChain.SufiPlatform.SufiCMS.Html;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.Site;
using SufiChain.SufiPlatform.Tags.Tags;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCMS.Delivery;

/// <summary>Maps pages and site settings to delivery DTOs for published output and previews.</summary>
public class CmsDeliveryBuilder : ITransientDependency
{
    protected ITagLinkRepository TagLinkRepository { get; }
    protected ITagRepository TagRepository { get; }
    protected ICurrentTenant CurrentTenant { get; }
    protected IFileStorageTrustedService FileStorage { get; }
    protected IStringLocalizer<SufiCMSResource> L { get; }

    public CmsDeliveryBuilder(
        ITagLinkRepository tagLinkRepository,
        ITagRepository tagRepository,
        ICurrentTenant currentTenant,
        IFileStorageTrustedService fileStorage,
        IStringLocalizer<SufiCMSResource> localizer)
    {
        TagLinkRepository = tagLinkRepository;
        TagRepository = tagRepository;
        CurrentTenant = currentTenant;
        FileStorage = fileStorage;
        L = localizer;
    }

    /// <summary>Picks the requested culture, falling back to the page's default culture.</summary>
    public static PageVariant? SelectVariant(Page page, string? culture, bool publishedOnly)
    {
        bool Usable(PageVariant? v) => v != null && (!publishedOnly || (v.IsPublished && v.PublishedHtml != null));

        var requested = page.FindVariant(culture);
        if (Usable(requested))
        {
            return requested;
        }

        var fallback = page.FindVariant(page.DefaultCulture);
        return Usable(fallback) ? fallback : page.Variants.FirstOrDefault(Usable);
    }

    public virtual async Task<CmsPublishedPageDto> BuildPageAsync(
        Page page,
        PageVariant variant,
        SiteSettings settings,
        bool draft,
        bool keepEditorIds = false)
    {
        var html = draft ? variant.DraftHtml : variant.PublishedHtml ?? string.Empty;
        if (!keepEditorIds)
        {
            html = await EnhanceImagesAsync(CmsHtml.StripEditorIds(html));
        }

        var css = draft ? variant.DraftCss : variant.PublishedCss;
        var js = draft ? variant.DraftJs : variant.PublishedJs;
        var hash = draft ? CmsPageMapper.DraftHash(variant) : variant.PublishedHash;

        var dto = new CmsPublishedPageDto
        {
            Id = page.Id,
            VariantId = variant.Id,
            Kind = page.Kind,
            Slug = page.Slug,
            Culture = variant.Culture,
            IsRightToLeft = SiteSettings.IsRightToLeft(variant.Culture),
            Url = CmsUrls.Page(page.Kind, page.Slug, variant.Culture, settings.DefaultCulture),
            Title = CmsSeedTitles.Localize(L, draft ? variant.Title : variant.PublishedTitle ?? variant.Title),
            Excerpt = variant.ExcerptFor(draft),
            Html = html,
            Css = css,
            Js = js,
            CssUrl = draft || string.IsNullOrWhiteSpace(css) || hash == null ? null : CmsUrls.PageAsset(variant.Id, hash, "css"),
            JsUrl = draft || string.IsNullOrWhiteSpace(js) || hash == null ? null : CmsUrls.PageAsset(variant.Id, hash, "js"),
            Hash = hash,
            PublishedAt = variant.PublishedAt ?? page.PublishedAt,
            LastModifiedAt = draft ? variant.DraftUpdatedAt : variant.PublishedAt,
            AuthorUserId = page.AuthorUserId,
            TemplateId = page.TemplateId,
            CoverImageFileId = variant.CoverImageFileIdFor(draft),
            CoverImageUrl = variant.CoverImageFileIdFor(draft) is { } cover ? CmsUrls.Media(cover) : null,
            MetaTitle = variant.MetaTitleFor(draft),
            MetaDescription = variant.MetaDescriptionFor(draft) ?? variant.ExcerptFor(draft),
            OgImageUrl = (variant.OgImageFileIdFor(draft) ?? variant.CoverImageFileIdFor(draft)) is { } og ? CmsUrls.Media(og) : null,
            CanonicalUrl = variant.CanonicalUrlFor(draft),
            NoIndex = variant.NoIndexFor(draft) || draft,
            ShowBreadcrumb = page.ShowBreadcrumb,
            ExpiresAt = draft ? null : page.ExpiresAt,
            Alternates = page.Variants
                .Where(v => draft || v.IsPublished)
                .Where(v => settings.IsCultureEnabled(v.Culture))
                .Select(v => new CmsAlternateDto { Culture = v.Culture, Url = CmsUrls.Page(page.Kind, page.Slug, v.Culture, settings.DefaultCulture) })
                .ToList(),
            Tags = page.Kind == PageKind.Post ? await GetTagNamesAsync(page.Id) : new List<string>(),
            IsPreview = draft
        };
        ApplyBlogIndexCopy(page, variant, dto);
        return dto;
    }

    /// <summary>
    /// A blog index that still has the built-in "Blog" label gets the localized title and description.
    /// An editor-written title or description is left as stored.
    /// </summary>
    protected virtual void ApplyBlogIndexCopy(Page page, PageVariant variant, CmsPublishedPageDto dto)
    {
        if (!CmsBlogIndex.IsPage(page.Kind, page.Slug))
        {
            return;
        }

        using (CultureHelper.Use(variant.Culture, variant.Culture))
        {
            if (CmsBlogIndex.UseDefaultTitle(dto.Title, dto.MetaTitle))
            {
                var title = LocalizedOrNull("Public:Blog:MetaTitle");
                if (!string.IsNullOrWhiteSpace(title))
                {
                    dto.Title = title;
                    dto.MetaTitle = title;
                }
            }

            if (string.IsNullOrWhiteSpace(dto.MetaDescription))
            {
                dto.MetaDescription = LocalizedOrNull("Public:Blog:MetaDescription");
            }
        }
    }

    protected virtual string? LocalizedOrNull(string key)
    {
        var localized = L[key];
        return localized.ResourceNotFound || string.IsNullOrWhiteSpace(localized.Value) || string.Equals(localized.Value, key, StringComparison.Ordinal)
            ? null
            : localized.Value;
    }

    public virtual CmsSiteDto BuildSite(SiteSettings settings, IReadOnlyDictionary<string, string>? cultureNames, bool draft)
    {
        var hash = settings.PublishedHash;
        var css = draft ? settings.DraftCss : settings.PublishedCss;
        var js = draft ? settings.DraftJs : settings.PublishedJs;
        return new CmsSiteDto
        {
            DefaultCulture = settings.DefaultCulture,
            Cultures = settings.GetEnabledCultures().Select(c => new Site.CmsCultureDto
            {
                Name = c,
                DisplayName = cultureNames != null && cultureNames.TryGetValue(c, out var name) ? name : NativeName(c),
                IsRightToLeft = SiteSettings.IsRightToLeft(c)
            }).ToList(),
            DesignTokens = settings.DesignTokens,
            CssUrl = !draft && hash != null && !string.IsNullOrWhiteSpace(css) ? CmsUrls.SiteAsset(hash, "css") : null,
            JsUrl = !draft && hash != null && !string.IsNullOrWhiteSpace(js) ? CmsUrls.SiteAsset(hash, "js") : null,
            ExternalStylesheets = settings.GetExternalStylesheets().ToList(),
            ExternalScripts = settings.GetExternalScripts().ToList(),
            HeaderPartialId = settings.HeaderPartialId,
            FooterPartialId = settings.FooterPartialId,
            NavigationMenuId = settings.NavigationMenuId,
            NotFoundPageId = settings.NotFoundPageId,
            ErrorPageId = settings.ErrorPageId,
            CookieConsentEnabled = settings.CookieConsentEnabled,
            PublishedHash = hash,
            DeliveryCorsOrigins = settings.GetDeliveryCorsOrigins().ToList(),
            PublicHosts = settings.GetPublicHosts().ToList(),
            EmbedsLiveChatWidget = LiveChatWidgetEmbed.Contains(js, string.Join('\n', settings.GetExternalScripts()))
        };
    }

    public static CmsSiteDto Detach(CmsSiteDto source)
    {
        return new CmsSiteDto
        {
            DefaultCulture = source.DefaultCulture,
            Cultures = source.Cultures.Select(culture => new CmsCultureDto
            {
                Name = culture.Name,
                DisplayName = culture.DisplayName,
                IsRightToLeft = culture.IsRightToLeft
            }).ToList(),
            DesignTokens = source.DesignTokens,
            CssUrl = source.CssUrl,
            JsUrl = source.JsUrl,
            ExternalStylesheets = source.ExternalStylesheets.ToList(),
            ExternalScripts = source.ExternalScripts.ToList(),
            HeaderPartialId = source.HeaderPartialId,
            FooterPartialId = source.FooterPartialId,
            NavigationMenuId = source.NavigationMenuId,
            NotFoundPageId = source.NotFoundPageId,
            ErrorPageId = source.ErrorPageId,
            CookieConsentEnabled = source.CookieConsentEnabled,
            PublishedHash = source.PublishedHash,
            DeliveryCorsOrigins = source.DeliveryCorsOrigins.ToList(),
            PublicHosts = source.PublicHosts.ToList(),
            VisitorChatLauncher = source.VisitorChatLauncher,
            EmbedsLiveChatWidget = source.EmbedsLiveChatWidget
        };
    }

    /// <summary>
    /// Media images get intrinsic <c>width</c>/<c>height</c> from File Manager (no layout shift), async decoding, and
    /// lazy loading except for the first image, which is usually the above-the-fold hero.
    /// </summary>
    public virtual async Task<string> EnhanceImagesAsync(string html)
    {
        if (string.IsNullOrEmpty(html)
            || html.IndexOf("<img", StringComparison.OrdinalIgnoreCase) < 0
            || html.IndexOf(CMSConsts.MediaUrlPrefix, StringComparison.OrdinalIgnoreCase) < 0)
        {
            return html;
        }

        var document = CmsHtml.Parse(html);
        var first = true;
        foreach (var image in document.QuerySelectorAll("img"))
        {
            var isFirst = first;
            first = false;
            var mediaId = CmsHtml.ExtractMediaIds(image.GetAttribute("src")).FirstOrDefault();
            if (mediaId == Guid.Empty)
            {
                continue;
            }

            if (!image.HasAttribute("decoding"))
            {
                image.SetAttribute("decoding", "async");
            }

            if (!isFirst && !image.HasAttribute("loading"))
            {
                image.SetAttribute("loading", "lazy");
            }

            if (image.HasAttribute("width") || image.HasAttribute("height"))
            {
                continue;
            }

            var file = await FileStorage.FindAsync(mediaId);
            if (file?.Width is > 0 && file.Height is > 0)
            {
                image.SetAttribute("width", file.Width.Value.ToString(CultureInfo.InvariantCulture));
                image.SetAttribute("height", file.Height.Value.ToString(CultureInfo.InvariantCulture));
            }
        }

        return CmsHtml.Serialize(document);
    }

    public virtual async Task<List<string>> GetTagNamesAsync(Guid pageId)
    {
        var links = await TagLinkRepository.GetListByEntityAsync(CMSConsts.TagLinkEntityType, pageId, CurrentTenant.Id);
        if (links.Count == 0)
        {
            return new List<string>();
        }

        var ids = links.Select(l => l.TagId).ToList();
        var tags = await TagRepository.GetListAsync(t => ids.Contains(t.Id));
        return tags.Where(t => t.Scope == CMSConsts.TagScope || t.Scope == CMSConsts.CategoryTagScope)
            .Select(t => t.Name)
            .OrderBy(n => n)
            .ToList();
    }

    public static string NativeName(string culture)
    {
        try
        {
            return CultureInfo.GetCultureInfo(culture).NativeName;
        }
        catch (CultureNotFoundException)
        {
            return culture;
        }
    }
}
