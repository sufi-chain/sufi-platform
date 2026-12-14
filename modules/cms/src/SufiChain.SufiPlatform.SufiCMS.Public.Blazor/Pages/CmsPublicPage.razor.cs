using System.Linq;
using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCMS;
using SufiChain.SufiPlatform.SufiCMS.Analytics;
using SufiChain.SufiPlatform.SufiCMS.Blocks;
using SufiChain.SufiPlatform.SufiCMS.Delivery;
using SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Blocks;
using SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Rendering;
using Volo.Abp;
using Volo.Abp.Authorization;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Pages;

public partial class CmsPublicPage : PublicCMSComponentBase
{
    public const string AnalyticsScriptPath = "_content/SufiChain.SufiPlatform.SufiCMS.Public.Blazor/cms-analytics.js";
    public const string InlineEditScriptPath = "_content/SufiChain.SufiPlatform.SufiCMS.Blazor/cms-inline-edit.js";
    public const string PreviewReviewScriptPath = "_content/SufiChain.SufiPlatform.SufiCMS.Blazor/cms-preview-review.js";

    private const string ContentSecurityPolicy = "object-src 'none'; base-uri 'self'; frame-ancestors 'self'; form-action 'self'";

    [Parameter] public string? Culture { get; set; }
    [Parameter] public string? Slug { get; set; }
    [Parameter] public string? Token { get; set; }
    [Parameter] public Guid? PageId { get; set; }

    [CascadingParameter] public HttpContext? HttpContext { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;
    [Inject] protected IPublicCmsAppService PublicCms { get; set; } = default!;
    [Inject] protected ICmsPreviewAppService PreviewCms { get; set; } = default!;
    [Inject] protected CmsPageComposer Composer { get; set; } = default!;
    [Inject] protected ILogger<CmsPublicPage> Logger { get; set; } = default!;

    protected CmsSiteDto Site { get; private set; } = new();
    protected CmsPublishedPageDto? CurrentPage { get; private set; }

    protected string BreadcrumbClass => CmsPublicChrome.BreadcrumbNavClass(CurrentPage?.ShowBreadcrumb == true);

    protected IReadOnlyList<(string Name, string Url)> PublicCrumbs =>
        CurrentPage == null
            ? Array.Empty<(string Name, string Url)>()
            : CmsPublicHead.BuildCrumbs(Site, CurrentPage, url => url ?? "/", L["Public:Home"].Value, L["Public:Blog:Title"].Value);
    protected CmsBlockRenderContext RenderContext { get; private set; } = new();
    protected IReadOnlyList<CmsHtmlSegment> HeaderSegments { get; private set; } = Array.Empty<CmsHtmlSegment>();
    protected IReadOnlyList<CmsHtmlSegment> BodySegments { get; private set; } = Array.Empty<CmsHtmlSegment>();
    protected IReadOnlyList<CmsHtmlSegment> FooterSegments { get; private set; } = Array.Empty<CmsHtmlSegment>();
    protected string ActiveCulture { get; private set; } = string.Empty;
    protected bool ShowVisitorChatLauncher { get; private set; }
    protected bool IsRightToLeft { get; private set; }
    protected bool IsDraft { get; private set; }
    private bool _notFoundSignaled;
    protected bool IsAdminPreview { get; private set; }
    protected bool IsEditMode { get; private set; }
    protected int StatusCode { get; private set; } = StatusCodes.Status200OK;
    protected string? DraftSiteCss { get; private set; }
    protected string? DraftSiteJs { get; private set; }
    /// <summary>
    /// Published menu assets for a page or post preview. The header partial is the document being
    /// edited, so it keeps draft styles and is not wrapped with this chrome.
    /// </summary>
    protected MarkupString PreviewMenuHead => new(CmsPublicChrome.PreviewHeadMarkup(
        IsAdminPreview && CurrentPage?.Kind is PageKind.Page or PageKind.Post,
        Site.PublishedHash));

    protected MarkupString TokenStyle { get; private set; }
    protected MarkupString JsonLd { get; private set; }
    protected MarkupString BodyScripts { get; private set; }
    private string? _analyticsRequestToken;

    protected string PageTitleText =>
        CurrentPage == null
            ? L[StatusCode == StatusCodes.Status404NotFound ? "Public:NotFound:Title" : "Public:Error:Title"].Value
            : ComposeTitle(CurrentPage.MetaTitle ?? CurrentPage.Title);

    protected override async Task OnInitializedAsync()
    {
        var path = "/" + NavigationManager.ToBaseRelativePath(NavigationManager.Uri).Split('?', '#')[0];
        HttpContext?.Response.Headers.Append("Content-Security-Policy", ContentSecurityPolicy);
        HttpContext?.Response.Headers.Append("X-Content-Type-Options", "nosniff");
        HttpContext?.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");

        try
        {
            if (CMSRouteMatcher.TryMatch(path, out var route))
            {
                await LoadAsync(route);
            }
            else
            {
                Site = await PublicCms.GetSiteAsync();
                ActiveCulture = Site.DefaultCulture;
                await RenderNotFoundAsync();
            }
        }
        catch (AbpAuthorizationException)
        {
            if (HttpContext?.User.Identity?.IsAuthenticated != true)
            {
                NavigationManager.NavigateTo("/account/login?returnUrl=" + Uri.EscapeDataString(path + new Uri(NavigationManager.Uri).Query), forceLoad: true);
                return;
            }

            SetStatus(StatusCodes.Status403Forbidden);
            CurrentPage = null;
            BodySegments = Fallback("Public:Forbidden:Title", "Public:Forbidden:Message");
        }
        catch (NavigationException)
        {
            throw;
        }
        catch (BusinessException exception) when (exception.Code is CMSErrorCodes.PageNotFound or CMSErrorCodes.PageVariantNotFound)
        {
            if (IsPublicHome(path))
            {
                if (Site == null)
                {
                    try
                    {
                        Site = await PublicCms.GetSiteAsync();
                    }
                    catch (Exception loadSite)
                    {
                        Logger.LogWarning(loadSite, "SufiCMS home could not load site settings for {Path}", path);
                    }
                }

                if (Site != null)
                {
                    var culture = string.IsNullOrWhiteSpace(ActiveCulture) ? Site.DefaultCulture : ActiveCulture;
                    RenderUnpublishedHome(culture);
                }
            }
            else
            {
                await RenderNotFoundAsync();
            }
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "SufiCMS failed to render {Path}", path);
            await RenderErrorAsync();
        }

        FinishContext();
    }

    protected virtual async Task LoadAsync(CmsRoute route)
    {
        switch (route.Kind)
        {
            case CmsRouteKind.Preview:
                await LoadPreviewAsync(Guid.Parse(route.Slug!));
                return;
            case CmsRouteKind.Share:
                Site = await PublicCms.GetSiteAsync();
                IsDraft = true;
                CurrentPage = await PublicCms.GetSharedPreviewAsync(route.Slug!);
                ActiveCulture = CurrentPage?.Culture ?? Site.DefaultCulture;
                break;
            default:
                Site = await PublicCms.GetSiteAsync();
                if (!TryResolveCulture(route.Culture, out var culture))
                {
                    ActiveCulture = string.IsNullOrWhiteSpace(Site.DefaultCulture) ? "en" : Site.DefaultCulture;
                    if (route.Kind == CmsRouteKind.Home && string.IsNullOrEmpty(route.Culture))
                    {
                        RenderUnpublishedHome(ActiveCulture);
                        return;
                    }

                    await RenderNotFoundAsync();
                    return;
                }

                ActiveCulture = culture;
                CurrentPage = await FindPublishedAsync(route, culture);
                break;
        }

        if (route.Kind == CmsRouteKind.Search && CurrentPage != null)
        {
            CurrentPage.NoIndex = true;
        }

        if (CurrentPage == null)
        {
            if (route.Kind == CmsRouteKind.Home)
            {
                RenderUnpublishedHome(ActiveCulture);
                return;
            }

            await RenderNotFoundAsync();
            return;
        }

        await ComposeAsync(CurrentPage);
        ShowVisitorChatLauncher = ResolveVisitorChatLauncher(route.Kind == CmsRouteKind.Home);
    }

    protected virtual async Task LoadPreviewAsync(Guid pageId)
    {
        IsDraft = true;
        IsAdminPreview = true;
        var query = QueryHelpers.ParseQuery(new Uri(NavigationManager.Uri).Query);
        var culture = query.TryGetValue("culture", out var requested) ? requested.ToString() : null;
        IsEditMode = query.TryGetValue("edit", out var edit) && edit == "1";

        Site = await PreviewCms.GetDraftSiteAsync();
        DraftSiteCss = await PreviewCms.GetDraftSiteCssAsync();
        DraftSiteJs = IsEditMode ? null : await PreviewCms.GetDraftSiteJsAsync();
        CurrentPage = await PreviewCms.GetDraftAsync(pageId, culture);
        ActiveCulture = CurrentPage.Culture;
        await ComposeAsync(CurrentPage);
    }

    protected virtual async Task<CmsPublishedPageDto?> FindPublishedAsync(CmsRoute route, string culture)
    {
        return route.Kind switch
        {
            CmsRouteKind.Home => await PublicCms.GetPageAsync(new GetPublishedPageInput { Slug = CMSConsts.HomeSlug, Kind = PageKind.Page, Culture = culture }),
            CmsRouteKind.Page => await PublicCms.GetPageAsync(new GetPublishedPageInput { Slug = route.Slug!, Kind = PageKind.Page, Culture = culture }),
            CmsRouteKind.Post => await PublicCms.GetPageAsync(new GetPublishedPageInput { Slug = route.Slug!, Kind = PageKind.Post, Culture = culture }),
            CmsRouteKind.BlogIndex => await PublicCms.GetPageAsync(new GetPublishedPageInput { Slug = CMSConsts.BlogSlug, Kind = PageKind.Page, Culture = culture })
                                      ?? BuiltInPage(culture, CmsUrls.BlogPath, "Public:Blog:MetaTitle", CmsBlockNames.BlogList, descriptionKey: "Public:Blog:MetaDescription"),
            CmsRouteKind.Category => BuiltInPage(
                culture,
                CmsUrls.CategoryPath + "/" + route.Slug,
                "Public:Blog:Title",
                CmsBlockNames.BlogList,
                blockAttributes: " tag=\"" + System.Net.WebUtility.HtmlEncode(route.Slug) + "\""),
            CmsRouteKind.Search => await PublicCms.GetPageAsync(new GetPublishedPageInput { Slug = CMSConsts.SearchSlug, Kind = PageKind.Page, Culture = culture })
                                   ?? BuiltInPage(culture, CmsUrls.SearchPath, "Public:Search:Title", CmsBlockNames.Search, noIndex: true),
            _ => null
        };
    }

    /// <summary>
    /// <c>/blog</c> and <c>/search</c> work before the site defines a page with that slug: a bare heading plus the
    /// block, styled only by the site's own CSS and template.
    /// </summary>
    protected virtual CmsPublishedPageDto BuiltInPage(
        string culture,
        string path,
        string titleKey,
        string blockName,
        bool noIndex = false,
        string? blockAttributes = null,
        string? descriptionKey = null)
    {
        var title = L[titleKey].Value;
        var description = LocalizedOrNull(descriptionKey);
        var html = "<main><h1>" + System.Net.WebUtility.HtmlEncode(title) + "</h1><cms-block name=\"" + blockName + "\"" + (blockAttributes ?? string.Empty) + "></cms-block></main>";
        return new CmsPublishedPageDto
        {
            Kind = PageKind.Page,
            Slug = path.Trim('/'),
            Culture = culture,
            IsRightToLeft = IsCultureRightToLeft(culture),
            Url = CmsUrls.Localize(path, culture, Site.DefaultCulture),
            Title = title,
            MetaTitle = title,
            MetaDescription = description,
            Html = html,
            Hash = "builtin-" + blockName,
            VariantId = CreateStableId(path + ":" + culture),
            NoIndex = noIndex,
            Alternates = Site.Cultures
                .Select(c => new CmsAlternateDto { Culture = c.Name, Url = CmsUrls.Localize(path, c.Name, Site.DefaultCulture) })
                .ToList()
        };
    }

    private string? LocalizedOrNull(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return null;
        }

        var value = L[key].Value;
        return string.IsNullOrWhiteSpace(value) || string.Equals(value, key, StringComparison.Ordinal) ? null : value;
    }

    protected virtual async Task ComposeAsync(CmsPublishedPageDto page)
    {
        IsRightToLeft = page.IsRightToLeft;
        if (string.Equals(page.Slug, CMSConsts.HomeSlug, StringComparison.OrdinalIgnoreCase))
        {
            page.Html = CmsPublicChrome.InsertMissingHomeAnchors(page.Html);
        }

        var template = page.TemplateId.HasValue ? await FindPartAsync(page.TemplateId.Value) : null;
        BodySegments = Composer.Compose(page, template);

        if (page.Kind is PageKind.Page or PageKind.Post)
        {
            var header = Site.HeaderPartialId.HasValue ? await FindPartAsync(Site.HeaderPartialId.Value) : null;
            var footer = Site.FooterPartialId.HasValue ? await FindPartAsync(Site.FooterPartialId.Value) : null;
            var publishedOptionalPages = await LoadPublishedOptionalPagesAsync();
            if (header != null)
            {
                // Same release as the public site: one desktop nav, and the mobile tree as the
                // sibling the published stylesheet keeps collapsed.
                header.Html = CmsPublicMenuLinks.OmitUnpublishedPageLinks(
                    CmsPublicChrome.PrepareHeaderHtml(header.Html, IsAdminPreview),
                    publishedOptionalPages);
            }

            if (footer != null)
            {
                footer.Html = CmsPublicMenuLinks.OmitUnpublishedPageLinks(footer.Html, publishedOptionalPages);
            }

            HeaderSegments = header == null ? Array.Empty<CmsHtmlSegment>() : Composer.Compose(header);
            FooterSegments = footer == null ? Array.Empty<CmsHtmlSegment>() : Composer.Compose(footer);
        }
    }

    private async Task<HashSet<string>> LoadPublishedOptionalPagesAsync()
    {
        var published = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var culture = string.IsNullOrWhiteSpace(ActiveCulture) ? Site.DefaultCulture : ActiveCulture;
        foreach (var slug in CmsPublicMenuLinks.OptionalPageSlugs)
        {
            try
            {
                var page = await PublicCms.GetPageAsync(new GetPublishedPageInput
                {
                    Slug = slug,
                    Kind = PageKind.Page,
                    Culture = culture
                });
                if (page != null)
                {
                    published.Add(slug);
                }
            }
            catch (Exception exception)
            {
                Logger.LogDebug(exception, "SufiCMS could not check published page {Slug}", slug);
            }
        }

        return published;
    }

    /// <summary>Templates and partials: drafts in admin preview, published output everywhere else.</summary>
    protected virtual async Task<CmsPublishedPageDto?> FindPartAsync(Guid id)
    {
        if (IsAdminPreview)
        {
            try
            {
                // Only the edited page's elements carry inline-edit IDs.
                var draft = await PreviewCms.GetDraftAsync(id, ActiveCulture);
                draft.Html = CmsPublicHead.StripEditorIds(draft.Html);
                draft.Hash += ":part";
                return draft;
            }
            catch (Exception exception) when (exception is not AbpAuthorizationException)
            {
                Logger.LogDebug(exception, "SufiCMS draft part {PartId} unavailable; using published output", id);
            }
        }

        return await PublicCms.GetPageByIdAsync(id, ActiveCulture);
    }

    /// <summary>
    /// No published homepage yet: return 200 with a localized placeholder so host 404 middleware does not hijack <c>/</c>.
    /// </summary>
    protected virtual void RenderUnpublishedHome(string culture)
    {
        if (HttpContext?.User.Identity?.IsAuthenticated == true)
        {
            NavigationManager.NavigateTo("/panel/dashboard", forceLoad: true);
            return;
        }

        ActiveCulture = string.IsNullOrWhiteSpace(culture) ? Site.DefaultCulture : culture;
        SetStatus(StatusCodes.Status200OK);
        CurrentPage = null;
        // Visitors do not see the admin sign-in hint. A signed-in editor was redirected to the panel above.
        BodySegments = VisitorPlaceholder(L["Public:Home:WelcomeTitle"].Value);
        ShowVisitorChatLauncher = ResolveVisitorChatLauncher(isPublicRoot: true);
    }

    private bool ResolveVisitorChatLauncher(bool isPublicRoot)
    {
        if (Site == null || IsDraft)
        {
            return false;
        }

        var scripts = Site.ExternalScripts.Count == 0 ? null : string.Join('\n', Site.ExternalScripts);
        return LiveChatPublicLauncherMarkup.ShouldRender(
            Site.VisitorChatLauncher,
            isPublicRoot,
            CurrentPage?.Html,
            CurrentPage?.Js,
            scripts);
    }

    protected virtual IReadOnlyList<CmsHtmlSegment> VisitorPlaceholder(string title)
    {
        var html = "<main><h1>" + Encode(title) + "</h1></main>";
        return new[] { new CmsHtmlSegment { Html = html } };
    }

    private static bool IsPublicHome(string path)
    {
        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return segments.Length == 0 ||
               (segments.Length == 1 && CMSRouteMatcher.IsCultureSegment(segments[0]));
    }

    protected virtual async Task RenderNotFoundAsync()
    {
        CurrentPage = null;
        try
        {
            var page = Site.NotFoundPageId.HasValue ? await PublicCms.GetPageByIdAsync(Site.NotFoundPageId.Value, ActiveCulture) : null;
            if (page == null)
            {
                BodySegments = Fallback("Public:NotFound:Title", "Public:NotFound:Message");
            }
            else
            {
                await ComposeAsync(page);
            }
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "SufiCMS not-found page failed to render");
            BodySegments = Fallback("Public:NotFound:Title", "Public:NotFound:Message");
        }

        // After the localized body is ready. NotFound() marks the SSR 404 as handled so the
        // endpoint flushes this page instead of clearing Content-Type for status-code re-execution.
        SignalHandledNotFound();
    }

    protected virtual async Task RenderErrorAsync()
    {
        SetStatus(StatusCodes.Status500InternalServerError);
        CurrentPage = null;
        HeaderSegments = Array.Empty<CmsHtmlSegment>();
        FooterSegments = Array.Empty<CmsHtmlSegment>();
        try
        {
            var page = Site.ErrorPageId.HasValue ? await PublicCms.GetPageByIdAsync(Site.ErrorPageId.Value, ActiveCulture) : null;
            BodySegments = page == null ? Fallback("Public:Error:Title", "Public:Error:Message") : Composer.Compose(page);
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "SufiCMS error page failed to render");
            BodySegments = Fallback("Public:Error:Title", "Public:Error:Message");
        }
    }

    protected virtual IReadOnlyList<CmsHtmlSegment> Fallback(string titleKey, string messageKey)
    {
        var home = CmsUrls.Localize("/", ActiveCulture, string.IsNullOrEmpty(Site.DefaultCulture) ? ActiveCulture : Site.DefaultCulture);
        var html = new StringBuilder()
            .Append("<main><h1>").Append(Encode(L[titleKey])).Append("</h1>")
            .Append("<p>").Append(Encode(L[messageKey])).Append("</p>")
            .Append("<p><a href=\"").Append(Encode(home)).Append("\">").Append(Encode(L["Public:BackToHome"])).Append("</a></p></main>")
            .ToString();
        return new[] { new CmsHtmlSegment { Html = html } };
    }

    protected virtual void FinishContext()
    {
        CaptureAnalyticsRequestToken();

        if (string.IsNullOrEmpty(ActiveCulture))
        {
            ActiveCulture = string.IsNullOrEmpty(Site.DefaultCulture) ? CultureInfo.CurrentUICulture.Name : Site.DefaultCulture;
        }

        if (CurrentPage == null)
        {
            IsRightToLeft = IsCultureRightToLeft(ActiveCulture);
        }

        var query = QueryHelpers.ParseQuery(new Uri(NavigationManager.Uri).Query)
            .ToDictionary(pair => pair.Key, pair => (string?)pair.Value.ToString(), StringComparer.OrdinalIgnoreCase);
        var authenticated = HttpContext?.User.Identity?.IsAuthenticated == true;
        RenderContext = new CmsBlockRenderContext
        {
            Site = Site,
            Page = CurrentPage,
            Culture = ActiveCulture,
            RequestPath = "/" + NavigationManager.ToBaseRelativePath(NavigationManager.Uri).Split('?', '#')[0],
            Query = query,
            IsPreview = IsDraft,
            IsAuthenticated = authenticated,
            AccountName = authenticated && HttpContext?.User != null
                ? AccountLoginBlock.ResolveDisplayName(HttpContext.User)
                : null
        };

        TokenStyle = new MarkupString(CmsPublicHead.BuildTokenStyle(Site.DesignTokens));
        BodyScripts = new MarkupString(BuildBodyScripts());
        JsonLd = CurrentPage == null || IsDraft
            ? default
            : new MarkupString(CmsPublicHead.BuildJsonLd(Site, CurrentPage, AbsoluteUrl, L["Public:Home"].Value, L["Public:Blog:Title"].Value));
    }

    /// <summary>
    /// Site scripts, then page scripts, then platform scripts, all deferred so they run in document order after
    /// parsing. Inline scripts only appear in draft previews, where hashed asset URLs do not exist yet.
    /// </summary>
    protected virtual string BuildBodyScripts()
    {
        var html = new StringBuilder();
        foreach (var script in Site.ExternalScripts)
        {
            AppendScript(html, script);
        }

        if (!string.IsNullOrWhiteSpace(Site.JsUrl))
        {
            AppendScript(html, Site.JsUrl);
        }
        else if (!string.IsNullOrWhiteSpace(DraftSiteJs))
        {
            html.Append("<script data-cms-site-js>").Append(EscapeScript(DraftSiteJs)).Append("</script>");
        }

        if (CurrentPage != null && !IsEditMode)
        {
            if (!string.IsNullOrWhiteSpace(CurrentPage.JsUrl))
            {
                AppendScript(html, CurrentPage.JsUrl);
            }
            else if (IsDraft && !string.IsNullOrWhiteSpace(CurrentPage.Js))
            {
                html.Append("<script data-cms-page-js>").Append(EscapeScript(CurrentPage.Js)).Append("</script>");
            }
        }

        if (CurrentPage != null && !IsDraft && StatusCode == StatusCodes.Status200OK)
        {
            var analyticsData = new Dictionary<string, string?>
            {
                ["data-page-id"] = CurrentPage.Id == Guid.Empty ? null : CurrentPage.Id.ToString(),
                ["data-culture"] = ActiveCulture,
                ["data-consent-required"] = Site.CookieConsentEnabled ? "true" : "false"
            };
            CmsPublicAnalyticsAntiforgery.ApplyScriptAttribute(analyticsData, _analyticsRequestToken);
            AppendScript(html, "/" + AnalyticsScriptPath, analyticsData);
        }

        if (IsEditMode && CurrentPage != null)
        {
            AppendScript(html, "/" + InlineEditScriptPath, new Dictionary<string, string?>
            {
                ["data-page-id"] = CurrentPage.Id.ToString(),
                ["data-culture"] = CurrentPage.Culture
            });
        }

        if (IsDraft)
        {
            AppendScript(html, "/" + PreviewReviewScriptPath);
        }

        return html.ToString();
    }

    /// <summary>
    /// Stores the antiforgery cookie pair and keeps the request token for the analytics script.
    /// Public CMS pages are static SSR, so this runs on the document response before the beacon.
    /// </summary>
    private void CaptureAnalyticsRequestToken()
    {
        _analyticsRequestToken = null;
        if (HttpContext?.RequestServices == null)
        {
            return;
        }

        try
        {
            if (HttpContext.RequestServices.GetService(typeof(IAntiforgery)) is IAntiforgery antiforgery)
            {
                _analyticsRequestToken = antiforgery.GetAndStoreTokens(HttpContext).RequestToken;
            }
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "SufiCMS could not issue an antiforgery token for public analytics.");
        }
    }

    private static void AppendScript(StringBuilder html, string source, IReadOnlyDictionary<string, string?>? data = null)
    {
        html.Append("<script src=\"").Append(Encode(source)).Append("\" defer");
        foreach (var (name, value) in data ?? new Dictionary<string, string?>())
        {
            if (value != null)
            {
                html.Append(' ').Append(name).Append("=\"").Append(Encode(value)).Append('"');
            }
        }

        html.Append("></script>");
    }

    protected bool TryResolveCulture(string? routeCulture, out string culture)
    {
        culture = string.IsNullOrWhiteSpace(Site.DefaultCulture) ? "en" : Site.DefaultCulture;
        if (string.IsNullOrEmpty(routeCulture))
        {
            // An unprefixed URL is the site default culture for every visitor (sufi-chain#943).
            return true;
        }

        // A prefixed default culture (e.g. /en) is served too; its canonical stays unprefixed.
        var match = CmsRouteCulture.ResolvePrefixed(routeCulture, Site.Cultures.Select(c => c.Name), Site.DefaultCulture);
        if (match == null)
        {
            return false;
        }

        culture = match;
        return true;
    }

    protected bool IsCultureRightToLeft(string culture) =>
        Site.Cultures.FirstOrDefault(c => string.Equals(c.Name, culture, StringComparison.OrdinalIgnoreCase))?.IsRightToLeft
        ?? SafeCulture(culture)?.TextInfo.IsRightToLeft
        ?? false;

    protected string AbsoluteUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return string.Empty;
        }

        if (Uri.TryCreate(url, UriKind.Absolute, out var absolute) && (absolute.Scheme == Uri.UriSchemeHttps || absolute.Scheme == Uri.UriSchemeHttp))
        {
            return absolute.ToString();
        }

        return NavigationManager.BaseUri.TrimEnd('/') + "/" + url.TrimStart('/');
    }

    protected string ComposeTitle(string title)
    {
        var siteName = Site.Identity.Name;
        return string.IsNullOrWhiteSpace(siteName) || string.Equals(title, siteName, StringComparison.OrdinalIgnoreCase)
            ? title
            : title + " | " + siteName;
    }

    protected string RssUrl => CmsUrls.Localize("/blog/rss.xml", ActiveCulture, Site.DefaultCulture);

    protected string? DefaultAlternateUrl =>
        CurrentPage?.Alternates.FirstOrDefault(a => string.Equals(a.Culture, Site.DefaultCulture, StringComparison.OrdinalIgnoreCase))?.Url;

    protected static string EscapeStyle(string css) => css.Replace("</", "<\\/", StringComparison.Ordinal);

    protected static string EscapeScript(string js) => js.Replace("</script", "<\\/script", StringComparison.OrdinalIgnoreCase);

    private void SetStatus(int statusCode)
    {
        StatusCode = statusCode;
        if (!CmsPublicNotFound.AssignsHttpStatusDuringRender(statusCode))
        {
            SignalHandledNotFound();
            return;
        }

        if (HttpContext != null && !HttpContext.Response.HasStarted)
        {
            HttpContext.Response.StatusCode = statusCode;
        }
    }

    /// <summary>
    /// Subscribes after the host <c>Router</c>, so an app that only supplies the legacy
    /// <c>NotFound</c> fragment does not replace this page. A non-empty path is enough for
    /// the endpoint to keep the buffered HTML and the text/html content type.
    /// </summary>
    private void SignalHandledNotFound()
    {
        StatusCode = StatusCodes.Status404NotFound;
        if (_notFoundSignaled)
        {
            return;
        }

        _notFoundSignaled = true;
        EventHandler<NotFoundEventArgs>? handler = null;
        handler = (_, args) =>
        {
            NavigationManager.OnNotFound -= handler!;
            args.Path = CmsPublicNotFound.MarkHandled(args.Path);
        };
        NavigationManager.OnNotFound += handler;
        NavigationManager.NotFound();
    }

    private static string Encode(string? value) => System.Net.WebUtility.HtmlEncode(value ?? string.Empty);

    private static CultureInfo? SafeCulture(string culture)
    {
        try
        {
            return CultureInfo.GetCultureInfo(culture);
        }
        catch (CultureNotFoundException)
        {
            return null;
        }
    }

    private static Guid CreateStableId(string value)
    {
        var bytes = System.Security.Cryptography.MD5.HashData(Encoding.UTF8.GetBytes(value));
        return new Guid(bytes);
    }
}
