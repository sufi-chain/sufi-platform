using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.SufiCMS;
using SufiChain.SufiPlatform.SufiCMS.Html;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.Site;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiCMS.Data;

/// <summary>
/// Seeds the starter site per tenant: <see cref="SiteSettings"/> (design tokens + global CSS), home, blog post
/// template, not-found page, header/footer partials and section templates. Each configured language gets a
/// published variant. Existing slugs are left untouched unless the page and the site CSS are still the first
/// starter. An untouched starter header is given the mobile menu when the starter stylesheet can take those
/// rules. A title that is still the raw seed key is replaced with the localized title.
/// </summary>
public class SufiCMSSiteSeedContributor : IDataSeedContributor, ITransientDependency
{
    private const string DefaultLanguageSettingName = "Abp.Localization.DefaultLanguage";
    private const string LayoutMarker = ".cms-hero__layout";
    private const string LegacyCss = "legacy/site.css";
    private const string WeakHeaderLogoRule = ".cms-site-brand__logo { block-size: 2rem; inline-size: auto; }";
    private const string HeaderLogoRule = ".cms-site .cms-site-brand__logo, .cms-site-brand__logo { display: block; block-size: 2rem; max-block-size: 2rem; inline-size: auto; object-fit: contain; }";
    private const string MobileNavMarker = ".cms-nav-toggle";
    private const string MobileNavStart = "/* cms-mobile-nav */";
    private const string MobileNavEnd = "/* /cms-mobile-nav */";
    private static readonly Regex PreviousNarrowLayoutQuery = new(
        @"@media \(max-width: 52rem\) \{\r?\n  \.cms-hero__layout,\r?\n  \.cms-split,\r?\n  \.cms-footer__grid,\r?\n  \.cms-search__form \{ grid-template-columns: 1fr; \}\r?\n  \.cms-header__inner,\r?\n  \.cms-header__tools \{ flex-wrap: wrap; \}\r?\n  \.cms-search button \{ inline-size: 100%; \}\r?\n\}",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly string[] FallbackCultures = ["fa", "en", "ar", "es"];

    /// <summary>Same bucket names as <c>CMSCacheBuckets</c>. The domain seed cannot reference that application type.</summary>
    private static readonly string[] PublicCacheBuckets = ["site", "pages", "posts", "navigation", "sitemap", "tags"];

    protected IPageRepository PageRepository { get; }
    protected ISiteSettingsRepository SiteSettingsRepository { get; }
    protected IGuidGenerator GuidGenerator { get; }
    protected ICurrentTenant CurrentTenant { get; }
    protected IClock Clock { get; }
    protected ISettingProvider SettingProvider { get; }
    protected ILanguageProvider LanguageProvider { get; }
    protected CmsHtmlAnnotator Annotator { get; }
    protected IStringLocalizer<SufiCMSResource> L { get; }
    protected IDistributedEventBus EventBus { get; }
    protected CmsDefaultNavigationMenuSelector NavigationMenuSelector { get; }

    public SufiCMSSiteSeedContributor(
        IPageRepository pageRepository,
        ISiteSettingsRepository siteSettingsRepository,
        IGuidGenerator guidGenerator,
        ICurrentTenant currentTenant,
        IClock clock,
        ISettingProvider settingProvider,
        ILanguageProvider languageProvider,
        CmsHtmlAnnotator annotator,
        IStringLocalizer<SufiCMSResource> localizer,
        IDistributedEventBus eventBus,
        CmsDefaultNavigationMenuSelector navigationMenuSelector)
    {
        PageRepository = pageRepository;
        SiteSettingsRepository = siteSettingsRepository;
        GuidGenerator = guidGenerator;
        CurrentTenant = currentTenant;
        Clock = clock;
        SettingProvider = settingProvider;
        LanguageProvider = languageProvider;
        Annotator = annotator;
        L = localizer;
        EventBus = eventBus;
        NavigationMenuSelector = navigationMenuSelector;
    }

    [UnitOfWork]
    public virtual async Task SeedAsync(DataSeedContext context)
    {
        using (CurrentTenant.Change(context.TenantId))
        {
            var cultures = await ResolveSeedCulturesAsync();
            var culture = await ResolveDefaultCultureAsync(cultures);
            var publicCacheDirty = false;
            using (CultureHelper.Use(culture))
            {
                var settings = await SiteSettingsRepository.FindCurrentAsync();
                var createdSettings = settings == null;
                settings ??= CreateSettings(culture, cultures);
                var culturesChanged = EnsureSeedCultures(settings, culture, cultures);
                void MarkPublishedChange() => publicCacheDirty = true;
                var designReady = createdSettings || await EnsureStarterDesignAsync(settings, MarkPublishedChange);
                if (!createdSettings && await EnsureStarterScriptAsync(settings))
                {
                    publicCacheDirty = true;
                }
                var mobileHeaderCssReady = HasMobileHeaderCss(settings.DraftCss)
                    && (string.IsNullOrWhiteSpace(settings.PublishedCss) || HasMobileHeaderCss(settings.PublishedCss));

                var (header, headerChanged) = await EnsurePageAsync(PageKind.Partial, CMSConsts.SiteHeaderSlug, "Seed:Partial:SiteHeader", CmsSeedResources.SiteHeader, culture, cultures, designReady, mobileHeaderCssReady: mobileHeaderCssReady);
                var (footer, footerChanged) = await EnsurePageAsync(PageKind.Partial, CMSConsts.SiteFooterSlug, "Seed:Partial:SiteFooter", CmsSeedResources.SiteFooter, culture, cultures, designReady);
                var (notFound, notFoundChanged) = await EnsurePageAsync(PageKind.Page, CMSConsts.NotFoundSlug, "Seed:Page:NotFound", CmsSeedResources.NotFound, culture, cultures, designReady);
                var (_, templateChanged) = await EnsurePageAsync(PageKind.Template, CMSConsts.BlogTemplateSlug, "Seed:Page:BlogPostTemplate", CmsSeedResources.BlogPostTemplate, culture, cultures, designReady);
                var (_, homeChanged) = await EnsurePageAsync(PageKind.Page, "home", "Seed:Page:Home", CmsSeedResources.Home, culture, cultures, designReady);
                var (_, heroChanged) = await EnsurePageAsync(PageKind.Partial, "section-hero", "Seed:Partial:SectionHero", CmsSeedResources.SectionHero, culture, cultures, designReady, isSectionTemplate: true);
                var (_, featuresChanged) = await EnsurePageAsync(PageKind.Partial, "section-features", "Seed:Partial:SectionFeatures", CmsSeedResources.SectionFeatures, culture, cultures, designReady, isSectionTemplate: true);
                var (_, ctaChanged) = await EnsurePageAsync(PageKind.Partial, "section-cta", "Seed:Partial:SectionCta", CmsSeedResources.SectionCta, culture, cultures, designReady, isSectionTemplate: true);
                publicCacheDirty |= headerChanged || footerChanged || notFoundChanged || templateChanged || homeChanged || heroChanged || featuresChanged || ctaChanged;
                var (_, aboutChanged) = await EnsurePageAsync(PageKind.Page, "about", "Seed:Page:About", "about.html", culture, cultures, designReady);
                var (_, contactChanged) = await EnsurePageAsync(PageKind.Page, "contact", "Seed:Page:Contact", "contact.html", culture, cultures, designReady);
                publicCacheDirty |= aboutChanged || contactChanged;
                publicCacheDirty |= await UpgradePageIfPresentAsync(PageKind.Page, "about", "about.html", designReady);
                publicCacheDirty |= await UpgradePageIfPresentAsync(PageKind.Page, "contact", "contact.html", designReady);
                publicCacheDirty |= await UpgradePageIfPresentAsync(PageKind.Page, "blog", "blog.html", designReady);
                publicCacheDirty |= await EnsureBlogIndexAsync(culture, cultures, designReady);

                var headerMissing = await IsMissingPageAsync(settings.HeaderPartialId);
                var footerMissing = await IsMissingPageAsync(settings.FooterPartialId);
                var notFoundMissing = await IsMissingPageAsync(settings.NotFoundPageId);
                if (createdSettings || culturesChanged || headerMissing || footerMissing || notFoundMissing)
                {
                    if (headerMissing || footerMissing)
                    {
                        settings.SetLayout(
                            headerMissing ? header.Id : settings.HeaderPartialId,
                            footerMissing ? footer.Id : settings.FooterPartialId,
                            settings.NavigationMenuId);
                    }

                    if (notFoundMissing)
                    {
                        settings.SetStatusPages(notFound.Id, settings.ErrorPageId);
                    }

                    if (createdSettings)
                    {
                        await SiteSettingsRepository.InsertAsync(settings, autoSave: true);
                    }
                    else
                    {
                        await SiteSettingsRepository.UpdateAsync(settings, autoSave: true);
                    }

                    publicCacheDirty = true;
                }

                if (await NavigationMenuSelector.SelectWhenUnsetAsync(context.TenantId))
                {
                    publicCacheDirty = true;
                }
            }

            if (publicCacheDirty)
            {
                await EventBus.PublishAsync(new SufiCMSContentChangedEto
                {
                    Id = GuidGenerator.Create(),
                    TenantId = context.TenantId,
                    OccurredAt = Clock.Now,
                    Buckets = PublicCacheBuckets.ToList()
                });
            }
        }
    }

    protected virtual SiteSettings CreateSettings(string culture, IReadOnlyList<string> cultures)
    {
        var settings = new SiteSettings(GuidGenerator.Create(), culture, CurrentTenant.Id);
        settings.SetCultures(culture, cultures);
        var css = CmsSeedResources.Read(CmsSeedResources.SiteCss);
        var script = CmsSeedResources.Read(CmsSeedResources.SiteJs);
        settings.SetDesignSystem(CmsSeedResources.Read(CmsSeedResources.DesignTokens), null, allowPageLevelStyles: false);
        settings.SetDraftAssets(css, script);
        settings.PublishAssets(CmsHtml.Hash(css, script), Clock.Now);
        return settings;
    }

    /// <summary>Adds any configured language that the site does not already enable. Does not remove languages.</summary>
    protected virtual bool EnsureSeedCultures(SiteSettings settings, string defaultCulture, IReadOnlyList<string> cultures)
    {
        var enabled = settings.GetEnabledCultures();
        var missing = cultures.Any(culture => !enabled.Contains(culture, StringComparer.OrdinalIgnoreCase));
        if (!missing)
        {
            return false;
        }

        settings.SetCultures(defaultCulture, enabled.Concat(cultures));
        return true;
    }

    /// <summary>
    /// Makes sure the blog index page exists and that a generic title or an empty description
    /// is replaced with the localized blog-index copy. An editor-written title or description stays.
    /// </summary>
    protected virtual async Task<bool> EnsureBlogIndexAsync(string culture, IReadOnlyList<string> cultures, bool designReady)
    {
        var (page, changed) = await EnsurePageAsync(
            PageKind.Page,
            CMSConsts.BlogSlug,
            "Public:Blog:MetaTitle",
            "blog.html",
            culture,
            cultures,
            designReady);
        if (ApplyBlogIndexDefaults(page))
        {
            await PageRepository.UpdateAsync(page, autoSave: true);
            changed = true;
        }

        return changed;
    }

    protected virtual bool ApplyBlogIndexDefaults(Page page)
    {
        var changed = false;
        foreach (var variant in page.Variants)
        {
            using (CultureHelper.Use(variant.Culture))
            {
                var title = L["Public:Blog:MetaTitle"];
                var description = L["Public:Blog:MetaDescription"];
                if (title.ResourceNotFound || description.ResourceNotFound)
                {
                    continue;
                }

                if (variant.ApplyBlogIndexDefaults(title.Value, description.Value))
                {
                    changed = true;
                }
            }
        }

        return changed;
    }

    protected virtual async Task<(Page Page, bool Changed)> EnsurePageAsync(
        PageKind kind,
        string slug,
        string titleKey,
        string seedFile,
        string culture,
        IReadOnlyList<string> cultures,
        bool designReady,
        bool isSectionTemplate = false,
        bool mobileHeaderCssReady = false)
    {
        var existing = await PageRepository.FindBySlugAsync(slug, kind, includeDetails: true);
        if (existing != null)
        {
            var changed = RepairSeedTitles(existing, titleKey);
            if (designReady && UpgradeLegacyHtml(existing, "legacy/" + seedFile, seedFile))
            {
                changed = true;
            }

            if (designReady && mobileHeaderCssReady && UpgradeStarterMobileHeader(existing, seedFile))
            {
                changed = true;
            }

            if (UpgradeStarterAccountLogin(existing, seedFile))
            {
                changed = true;
            }

            if (AddMissingCultureVariants(existing, titleKey, seedFile, cultures))
            {
                changed = true;
            }

            if (string.Equals(seedFile, CmsSeedResources.Home, StringComparison.OrdinalIgnoreCase)
                && StampHomeAnchors(existing))
            {
                changed = true;
            }

            if (string.Equals(seedFile, CmsSeedResources.SiteFooter, StringComparison.OrdinalIgnoreCase)
                && AddStarterFooterPageLinks(existing))
            {
                changed = true;
            }

            if (string.Equals(seedFile, CmsSeedResources.SiteHeader, StringComparison.OrdinalIgnoreCase)
                && LiftHeaderNavigation(existing))
            {
                changed = true;
            }

            if (changed)
            {
                await PageRepository.UpdateAsync(existing, autoSave: true);
            }

            return (existing, changed);
        }

        var page = new Page(GuidGenerator.Create(), kind, slug, culture, CurrentTenant.Id);
        page.SetSectionTemplate(isSectionTemplate);
        AddMissingCultureVariants(page, titleKey, seedFile, cultures);
        if (string.Equals(seedFile, CmsSeedResources.Home, StringComparison.OrdinalIgnoreCase))
        {
            StampHomeAnchors(page);
        }

        if (string.Equals(seedFile, CmsSeedResources.SiteFooter, StringComparison.OrdinalIgnoreCase))
        {
            AddStarterFooterPageLinks(page);
        }

        await PageRepository.InsertAsync(page, autoSave: true);
        return (page, true);
    }

    /// <summary>True when the layout still points at a page that was removed before this seed.</summary>
    protected virtual async Task<bool> IsMissingPageAsync(Guid? pageId)
    {
        return !pageId.HasValue || await PageRepository.FindAsync(pageId.Value) == null;
    }

    /// <summary>Publishes a starter variant for each configured language that the page does not have yet.</summary>
    protected virtual bool AddMissingCultureVariants(Page page, string titleKey, string seedFile, IReadOnlyList<string> cultures)
    {
        var changed = false;
        foreach (var itemCulture in cultures)
        {
            if (page.FindVariant(itemCulture) != null)
            {
                continue;
            }

            using (CultureHelper.Use(itemCulture))
            {
                var variant = page.AddVariant(GuidGenerator.Create(), itemCulture, L[titleKey].Value);
                var html = Annotator.Annotate(CmsSeedResources.Read(seedFile, itemCulture));
                variant.SetDraft(html, null, null, Clock.Now);
                page.Publish(Clock.Now, v => CmsHtml.Hash(v.DraftHtml, v.DraftCss, v.DraftJs), itemCulture);
                changed = true;
            }
        }

        return changed;
    }

    protected virtual bool RepairSeedTitles(Page page, string titleKey)
    {
        var changed = false;
        foreach (var variant in page.Variants)
        {
            using (CultureHelper.Use(variant.Culture))
            {
                if (variant.ReplaceUntranslatedSeedTitle(titleKey, L[titleKey].Value))
                {
                    changed = true;
                }
            }
        }

        return changed;
    }

    /// <summary>
    /// Installs the starter tokens and stylesheet when the site has none, and replaces the first starter
    /// stylesheet when that is still what is stored. A customized stylesheet is left in place.
    /// </summary>
    protected virtual async Task<bool> EnsureStarterDesignAsync(SiteSettings settings, Action markPublishedChange)
    {
        var changed = false;
        var tokens = settings.DesignTokens?.Trim();
        if (string.IsNullOrEmpty(tokens) || tokens == "{}")
        {
            settings.SetDesignSystem(
                CmsSeedResources.Read(CmsSeedResources.DesignTokens),
                settings.DesignNotes,
                settings.AllowPageLevelStyles);
            changed = true;
        }

        var hasLayout = settings.DraftCss?.Contains(LayoutMarker, StringComparison.Ordinal) == true;
        if (!hasLayout)
        {
            var legacy = NormalizeCss(CmsSeedResources.Read(LegacyCss));
            var draft = NormalizeCss(settings.DraftCss);
            if (draft.Length == 0 || (legacy.Length > 0 && string.Equals(draft, legacy, StringComparison.Ordinal)))
            {
                var current = CmsSeedResources.Read(CmsSeedResources.SiteCss);
                var publish = string.IsNullOrWhiteSpace(settings.PublishedCss)
                    || string.Equals(NormalizeCss(settings.PublishedCss), legacy, StringComparison.Ordinal);
                settings.SetDraftAssets(current, settings.DraftJs);
                if (publish)
                {
                    settings.PublishAssets(CmsHtml.Hash(current, settings.DraftJs), Clock.Now);
                }

                changed = true;
                hasLayout = true;
            }
        }

        if (StrengthenHeaderLogoRule(settings))
        {
            changed = true;
        }

        if (AddMobileHeaderMenu(settings))
        {
            changed = true;
        }

        if (changed)
        {
            await SiteSettingsRepository.UpdateAsync(settings, autoSave: true);
            markPublishedChange();
        }

        return hasLayout;
    }

    /// <summary>
    /// Publishes the starter script when a starter site has none and no unpublished draft.
    /// A site that already has script text, or whose draft CSS differs from the published CSS, is left alone.
    /// </summary>
    protected virtual async Task<bool> EnsureStarterScriptAsync(SiteSettings settings)
    {
        if (!string.IsNullOrWhiteSpace(settings.PublishedJs) || !string.IsNullOrWhiteSpace(settings.DraftJs))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(settings.PublishedCss)
            || !settings.PublishedCss.Contains(LayoutMarker, StringComparison.Ordinal)
            || !string.Equals(settings.DraftCss ?? string.Empty, settings.PublishedCss, StringComparison.Ordinal))
        {
            return false;
        }

        var script = CmsSeedResources.Read(CmsSeedResources.SiteJs);
        if (script.Length == 0)
        {
            return false;
        }

        settings.SetDraftAssets(settings.PublishedCss, script);
        settings.PublishAssets(CmsHtml.Hash(settings.PublishedCss, script), Clock.Now);
        await SiteSettingsRepository.UpdateAsync(settings, autoSave: true);
        return true;
    }

    /// <summary>
    /// The starter logo rule lost to <c>.cms-site img { block-size: auto }</c>, so a large logo
    /// stretched the header. Replace that exact rule and leave any other logo size alone.
    /// </summary>
    protected virtual bool StrengthenHeaderLogoRule(SiteSettings settings)
    {
        var originalDraft = settings.DraftCss;
        var draft = StrengthenHeaderLogoCss(originalDraft);
        var published = StrengthenHeaderLogoCss(settings.PublishedCss);
        if (draft == null && published == null)
        {
            return false;
        }

        var draftJs = settings.DraftJs;
        if (published != null)
        {
            settings.SetDraftAssets(published, settings.PublishedJs);
            settings.PublishAssets(CmsHtml.Hash(published, settings.PublishedJs), Clock.Now);
        }

        settings.SetDraftAssets(draft ?? originalDraft, draftJs);
        return true;
    }

    protected static string? StrengthenHeaderLogoCss(string? css)
    {
        if (string.IsNullOrEmpty(css)
            || css.Contains(".cms-site .cms-site-brand__logo", StringComparison.Ordinal)
            || !css.Contains(WeakHeaderLogoRule, StringComparison.Ordinal))
        {
            return null;
        }

        return css.Replace(WeakHeaderLogoRule, HeaderLogoRule, StringComparison.Ordinal);
    }

    /// <summary>
    /// Inserts the starter mobile-nav rules when the stylesheet still ends with the first narrow layout query.
    /// A stylesheet that already has the menu toggle, or that no longer matches that query, is left alone.
    /// </summary>
    protected virtual bool AddMobileHeaderMenu(SiteSettings settings)
    {
        var originalDraft = settings.DraftCss;
        var draft = AddMobileHeaderMenuCss(originalDraft);
        var published = AddMobileHeaderMenuCss(settings.PublishedCss);
        if (draft == null && published == null)
        {
            return false;
        }

        var draftJs = settings.DraftJs;
        if (published != null)
        {
            settings.SetDraftAssets(published, settings.PublishedJs);
            settings.PublishAssets(CmsHtml.Hash(published, settings.PublishedJs), Clock.Now);
        }

        settings.SetDraftAssets(draft ?? originalDraft, draftJs);
        return true;
    }

    protected static string? AddMobileHeaderMenuCss(string? css)
    {
        if (string.IsNullOrEmpty(css) || HasMobileHeaderCss(css) || !PreviousNarrowLayoutQuery.IsMatch(css))
        {
            return null;
        }

        var replacement = ReadMobileNavCss();
        if (replacement.Length == 0)
        {
            return null;
        }

        if (css.Contains("\r\n", StringComparison.Ordinal))
        {
            replacement = replacement.Replace("\n", "\r\n", StringComparison.Ordinal);
        }

        return PreviousNarrowLayoutQuery.Replace(css, replacement, 1);
    }

    protected static bool HasMobileHeaderCss(string? css) =>
        css?.Contains(MobileNavMarker, StringComparison.Ordinal) == true;

    protected static string ReadMobileNavCss()
    {
        var css = NormalizeCss(CmsSeedResources.Read(CmsSeedResources.SiteCss));
        var start = css.IndexOf(MobileNavStart, StringComparison.Ordinal);
        var end = css.IndexOf(MobileNavEnd, StringComparison.Ordinal);
        if (start < 0 || end < start)
        {
            return string.Empty;
        }

        return css.Substring(start, end + MobileNavEnd.Length - start).Trim();
    }

    /// <summary>
    /// Replaces a header that is still the starter skeleton (legacy row or the later tools row) with the
    /// seeded mobile menu. Customized header markup is left in place.
    /// </summary>
    protected virtual bool UpgradeStarterMobileHeader(Page page, string seedFile)
    {
        var changed = false;
        var publishCultures = new List<string>();
        foreach (var variant in page.Variants)
        {
            if (!IsUntouchedStarterHeader(variant.DraftHtml))
            {
                continue;
            }

            var next = Annotator.Annotate(CmsSeedResources.Read(seedFile, variant.Culture));
            if (string.IsNullOrWhiteSpace(next))
            {
                continue;
            }

            var wasClean = !variant.HasUnpublishedChanges();
            variant.SetDraft(next, variant.DraftCss, variant.DraftJs, Clock.Now);
            changed = true;
            if (wasClean)
            {
                publishCultures.Add(variant.Culture);
            }
        }

        foreach (var variantCulture in publishCultures)
        {
            page.Publish(Clock.Now, v => CmsHtml.Hash(v.DraftHtml, v.DraftCss, v.DraftJs), variantCulture);
        }

        return changed;
    }

    /// <summary>
    /// Adds the account login block to a starter header that already has the mobile menu and the
    /// language switcher. Customized header markup is left in place.
    /// </summary>
    protected virtual bool UpgradeStarterAccountLogin(Page page, string seedFile)
    {
        var changed = false;
        var publishCultures = new List<string>();
        foreach (var variant in page.Variants)
        {
            if (!IsStarterHeaderMissingLogin(variant.DraftHtml))
            {
                continue;
            }

            var next = Annotator.Annotate(CmsSeedResources.Read(seedFile, variant.Culture));
            if (string.IsNullOrWhiteSpace(next) || !next.Contains(CmsBlockNames.AccountLogin, StringComparison.Ordinal))
            {
                continue;
            }

            var wasClean = !variant.HasUnpublishedChanges();
            variant.SetDraft(next, variant.DraftCss, variant.DraftJs, Clock.Now);
            changed = true;
            if (wasClean)
            {
                publishCultures.Add(variant.Culture);
            }
        }

        foreach (var variantCulture in publishCultures)
        {
            page.Publish(Clock.Now, v => CmsHtml.Hash(v.DraftHtml, v.DraftCss, v.DraftJs), variantCulture);
        }

        return changed;
    }

    protected virtual bool IsStarterHeaderMissingLogin(string? html)
    {
        if (string.IsNullOrWhiteSpace(html) || html.Contains(CmsBlockNames.AccountLogin, StringComparison.Ordinal))
        {
            return false;
        }

        var top = CmsHtml.Parse(html).Body?.Children.ToList();
        if (top == null || top.Count != 1 || !IsTag(top[0], "header") || !HasClass(top[0], "cms-header"))
        {
            return false;
        }

        var headerChildren = top[0].Children.ToList();
        if (headerChildren.Count != 1 || !IsTag(headerChildren[0], "div") || !HasClass(headerChildren[0], "cms-header__inner"))
        {
            return false;
        }

        var inner = headerChildren[0].Children.ToList();
        if (inner.Count != 2
            || !IsBlock(inner[0], CmsBlockNames.SiteBrand)
            || !IsTag(inner[1], "div")
            || !HasClass(inner[1], "cms-header__tools"))
        {
            return false;
        }

        var tools = inner[1].Children.ToList();
        return tools.Count == 2 && IsMobileNavToggle(tools[0]) && IsBlock(tools[1], CmsBlockNames.LanguageSwitcher);
    }

    protected virtual bool IsUntouchedStarterHeader(string? html)
    {
        if (string.IsNullOrWhiteSpace(html) || html.Contains(MobileNavMarker, StringComparison.Ordinal))
        {
            return false;
        }

        var top = CmsHtml.Parse(html).Body?.Children.ToList();
        if (top == null || top.Count != 1 || !IsTag(top[0], "header") || !HasClass(top[0], "cms-header"))
        {
            return false;
        }

        var headerChildren = top[0].Children.ToList();
        if (headerChildren.Count != 1 || !IsTag(headerChildren[0], "div") || !HasClass(headerChildren[0], "cms-header__inner"))
        {
            return false;
        }

        var inner = headerChildren[0].Children.ToList();
        if (inner.Count == 3
            && IsBlock(inner[0], "site.brand")
            && IsNavMenu(inner[1])
            && IsBlock(inner[2], "language.switcher"))
        {
            return true;
        }

        if (inner.Count != 2
            || !IsBlock(inner[0], "site.brand")
            || !IsTag(inner[1], "div")
            || !HasClass(inner[1], "cms-header__tools"))
        {
            return false;
        }

        var tools = inner[1].Children.ToList();
        return tools.Count == 2 && IsNavMenu(tools[0]) && IsBlock(tools[1], "language.switcher");
    }

    private static bool IsMobileNavToggle(IElement element)
    {
        if (!IsTag(element, "details") || !HasClass(element, "cms-nav-toggle"))
        {
            return false;
        }

        var nav = element.Children.FirstOrDefault(child => IsNavMenu(child));
        return nav != null && element.Children.Count(child => IsTag(child, "nav")) == 1;
    }

    private static bool IsNavMenu(IElement element)
    {
        var children = element.Children.ToList();
        return IsTag(element, "nav")
            && HasClass(element, "cms-nav")
            && children.Count == 1
            && IsBlock(children[0], "menu");
    }

    private static bool IsBlock(IElement element, string name) =>
        IsTag(element, "cms-block")
        && string.Equals(element.GetAttribute("name"), name, StringComparison.Ordinal);

    private static bool IsTag(IElement element, string tag) =>
        string.Equals(element.LocalName, tag, StringComparison.OrdinalIgnoreCase);

    private static bool HasClass(IElement element, string className)
    {
        var tokens = element.GetAttribute("class")?.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return tokens != null && tokens.Contains(className, StringComparer.Ordinal);
    }

    /// <summary>Publishes a starter header whose menu is no longer trapped in a closed details element.</summary>
    protected virtual bool LiftHeaderNavigation(Page page)
    {
        var changed = false;
        var publishCultures = new List<string>();
        foreach (var variant in page.Variants)
        {
            var next = CmsPublicChrome.ReleaseHeaderMenu(variant.DraftHtml);
            if (string.Equals(next, variant.DraftHtml ?? string.Empty, StringComparison.Ordinal))
            {
                continue;
            }

            var wasClean = !variant.HasUnpublishedChanges();
            variant.SetDraft(next, variant.DraftCss, variant.DraftJs, Clock.Now);
            changed = true;
            if (wasClean)
            {
                publishCultures.Add(variant.Culture);
            }
        }

        foreach (var variantCulture in publishCultures)
        {
            page.Publish(Clock.Now, v => CmsHtml.Hash(v.DraftHtml, v.DraftCss, v.DraftJs), variantCulture);
        }

        return changed;
    }

    /// <summary>Publishes the public-menu section ids onto a home page that does not already contain them.</summary>
    protected virtual bool StampHomeAnchors(Page page)
    {
        var changed = false;
        var publishCultures = new List<string>();
        foreach (var variant in page.Variants)
        {
            var next = CmsPublicChrome.InsertMissingHomeAnchors(variant.DraftHtml);
            if (string.Equals(next, variant.DraftHtml ?? string.Empty, StringComparison.Ordinal))
            {
                continue;
            }

            var wasClean = !variant.HasUnpublishedChanges();
            variant.SetDraft(next, variant.DraftCss, variant.DraftJs, Clock.Now);
            changed = true;
            if (wasClean)
            {
                publishCultures.Add(variant.Culture);
            }
        }

        foreach (var variantCulture in publishCultures)
        {
            page.Publish(Clock.Now, v => CmsHtml.Hash(v.DraftHtml, v.DraftCss, v.DraftJs), variantCulture);
        }

        return changed;
    }

    /// <summary>Removes the extra About, Contact, and Blog list when the footer already renders the site menu.</summary>
    protected virtual bool AddStarterFooterPageLinks(Page page)
    {
        var changed = false;
        var publishCultures = new List<string>();
        foreach (var variant in page.Variants)
        {
            string about;
            string contact;
            string blog;
            using (CultureHelper.Use(variant.Culture))
            {
                about = L["Public:About"].Value;
                contact = L["Public:Contact"].Value;
                blog = L["Public:Blog:Title"].Value;
            }

            var next = CmsPublicChrome.InsertFooterPageLinks(variant.DraftHtml, about, contact, blog);
            if (string.Equals(next, variant.DraftHtml ?? string.Empty, StringComparison.Ordinal))
            {
                continue;
            }

            var wasClean = !variant.HasUnpublishedChanges();
            variant.SetDraft(next, variant.DraftCss, variant.DraftJs, Clock.Now);
            changed = true;
            if (wasClean)
            {
                publishCultures.Add(variant.Culture);
            }
        }

        foreach (var variantCulture in publishCultures)
        {
            page.Publish(Clock.Now, v => CmsHtml.Hash(v.DraftHtml, v.DraftCss, v.DraftJs), variantCulture);
        }

        return changed;
    }

    /// <summary>
    /// Updates a starter page that already exists (About, Contact, Blog) when its markup is still the first starter.
    /// Does not create the page.
    /// </summary>
    protected virtual async Task<bool> UpgradePageIfPresentAsync(PageKind kind, string slug, string seedFile, bool designReady)
    {
        if (!designReady)
        {
            return false;
        }

        var existing = await PageRepository.FindBySlugAsync(slug, kind, includeDetails: true);
        if (existing == null || !UpgradeLegacyHtml(existing, "legacy/" + seedFile, seedFile))
        {
            return false;
        }

        await PageRepository.UpdateAsync(existing, autoSave: true);
        return true;
    }

    protected virtual bool UpgradeLegacyHtml(Page page, string legacyFile, string seedFile)
    {
        var legacy = Fingerprint(CmsSeedResources.Read(legacyFile));
        if (legacy.Length == 0)
        {
            return false;
        }

        var changed = false;
        var publishCultures = new List<string>();
        foreach (var variant in page.Variants)
        {
            if (!string.Equals(Fingerprint(variant.DraftHtml), legacy, StringComparison.Ordinal))
            {
                continue;
            }

            var next = Annotator.Annotate(CmsSeedResources.Read(seedFile, variant.Culture));
            var wasClean = !variant.HasUnpublishedChanges();
            variant.SetDraft(next, variant.DraftCss, variant.DraftJs, Clock.Now);
            changed = true;
            if (wasClean)
            {
                publishCultures.Add(variant.Culture);
            }
        }

        foreach (var variantCulture in publishCultures)
        {
            page.Publish(Clock.Now, v => CmsHtml.Hash(v.DraftHtml, v.DraftCss, v.DraftJs), variantCulture);
        }

        return changed;
    }

    protected virtual string Fingerprint(string? html) => CmsHtml.ToPlainText(html);

    protected static string NormalizeCss(string? css) =>
        (css ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Trim();

    protected virtual async Task<IReadOnlyList<string>> ResolveSeedCulturesAsync()
    {
        var languages = await LanguageProvider.GetLanguagesAsync();
        var cultures = languages
            .Select(language => string.IsNullOrWhiteSpace(language.CultureName) ? language.UiCultureName : language.CultureName)
            .Where(culture => !string.IsNullOrWhiteSpace(culture))
            .Select(culture => culture.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return cultures.Count == 0 ? FallbackCultures : cultures;
    }

    protected virtual async Task<string> ResolveDefaultCultureAsync(IReadOnlyList<string> cultures)
    {
        var configured = await SettingProvider.GetOrNullAsync(DefaultLanguageSettingName);
        var culture = string.IsNullOrWhiteSpace(configured) ? "en" : configured!.Split(';')[0].Trim();
        if (culture.Length == 0)
        {
            culture = "en";
        }

        var match = cultures.FirstOrDefault(item => string.Equals(item, culture, StringComparison.OrdinalIgnoreCase))
            ?? cultures.FirstOrDefault(item => culture.StartsWith(item + "-", StringComparison.OrdinalIgnoreCase));
        return match ?? cultures.FirstOrDefault() ?? "en";
    }
}
