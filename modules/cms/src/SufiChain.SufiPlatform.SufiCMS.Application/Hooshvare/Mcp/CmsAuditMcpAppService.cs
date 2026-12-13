using System.Globalization;
using System.Text.Json;
using AngleSharp.Dom;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiCMS.Analytics;
using SufiChain.SufiPlatform.SufiCMS.Engagement;
using SufiChain.SufiPlatform.SufiCMS.Html;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.Permissions;
using SufiChain.SufiPlatform.SufiCMS.Seo;
using SufiChain.SufiPlatform.SufiCMS.Site;

namespace SufiChain.SufiPlatform.SufiCMS.Hooshvare.Mcp;

/// <summary>
/// Read-only site health tools for SiteOps. Findings are heuristics over drafts; fixes go through the
/// draft and proposal tools so the user stays in control.
/// </summary>
[Authorize(CMSPermissions.Pages.Default)]
public class CmsAuditMcpAppService : SufiApplicationService
{
    private const int MaxAuditedPages = 200;
    private const int MaxFindings = 150;
    private const int MetaTitleMaxLength = 60;
    private const int MetaDescriptionMaxLength = 160;
    private const long LargeImageBytes = 500 * 1024;
    private const int LargeImageWidth = 2400;
    private const int LargeCssBytes = 100 * 1024;
    private const double MinTextContrast = 4.5;

    protected IPageRepository PageRepository => LazyServiceProvider.LazyGetRequiredService<IPageRepository>();
    protected IFileItemRepository FileItemRepository => LazyServiceProvider.LazyGetRequiredService<IFileItemRepository>();
    protected CmsSiteSettingsProvider SiteSettingsProvider => LazyServiceProvider.LazyGetRequiredService<CmsSiteSettingsProvider>();
    protected ISeoAppService SeoAppService => LazyServiceProvider.LazyGetRequiredService<ISeoAppService>();
    protected IAnalyticsAppService AnalyticsAppService => LazyServiceProvider.LazyGetRequiredService<IAnalyticsAppService>();
    protected IEngagementModerationAppService ModerationAppService => LazyServiceProvider.LazyGetRequiredService<IEngagementModerationAppService>();

    public CmsAuditMcpAppService()
    {
        LocalizationResource = typeof(SufiCMSResource);
    }

    [SufiAiMcpTool(SufiCMSHooshvareKeys.Tools.SeoAudit,
        "Checks SEO fields of every page and post language version: missing or too long titles and descriptions, duplicate titles, " +
        "missing social images, and published pages hidden from search. Fix with cms.seo.save_draft_meta after the user agrees.", ReadOnly = true, Effect = AgentActionEffect.Read)]
    [Authorize(CMSPermissions.Seo.Default)]
    public virtual async Task<object> SeoAuditAsync()
    {
        var overview = (await SeoAppService.GetPageSeoOverviewAsync())
            .Where(p => p.Kind is PageKind.Page or PageKind.Post)
            .ToList();
        var findings = new List<object>();

        foreach (var item in overview)
        {
            if (string.IsNullOrWhiteSpace(item.MetaTitle))
            {
                findings.Add(Finding(item, "MissingMetaTitle"));
            }
            else if (item.MetaTitle!.Length > MetaTitleMaxLength)
            {
                findings.Add(Finding(item, "MetaTitleTooLong", item.MetaTitle.Length.ToString(CultureInfo.InvariantCulture)));
            }

            if (string.IsNullOrWhiteSpace(item.MetaDescription))
            {
                findings.Add(Finding(item, "MissingMetaDescription"));
            }
            else if (item.MetaDescription!.Length > MetaDescriptionMaxLength)
            {
                findings.Add(Finding(item, "MetaDescriptionTooLong", item.MetaDescription.Length.ToString(CultureInfo.InvariantCulture)));
            }

            if (!item.HasOgImage)
            {
                findings.Add(Finding(item, "MissingSocialImage"));
            }

            if (item.IsPublished && item.NoIndex)
            {
                findings.Add(Finding(item, "PublishedButNoIndex"));
            }
        }

        foreach (var duplicate in overview
                     .GroupBy(p => (p.Culture, Title: (string.IsNullOrWhiteSpace(p.MetaTitle) ? p.Title : p.MetaTitle!).Trim()), TupleComparer)
                     .Where(g => g.Count() > 1 && !string.IsNullOrWhiteSpace(g.Key.Title)))
        {
            foreach (var item in duplicate)
            {
                findings.Add(Finding(item, "DuplicateTitle", duplicate.Key.Title));
            }
        }

        return new
        {
            AuditedVersions = overview.Count,
            FindingCount = findings.Count,
            Findings = findings.Take(MaxFindings).ToList()
        };

        static object Finding(PageSeoOverviewDto item, string code, string? detail = null) => new
        {
            item.PageId,
            item.Slug,
            item.Culture,
            Code = code,
            Detail = detail
        };
    }

    [SufiAiMcpTool(SufiCMSHooshvareKeys.Tools.AccessibilityAudit,
        "Checks page drafts for accessibility problems: images without alt text, missing or multiple h1, skipped heading levels, " +
        "links and buttons without text, and low contrast between text and background design tokens. Omit pageId to check the whole site.", ReadOnly = true, Effect = AgentActionEffect.Read)]
    public virtual async Task<object> AccessibilityAuditAsync(Guid? pageId = null, string? culture = null)
    {
        var settings = await SiteSettingsProvider.GetOrCreateAsync();
        var findings = new List<object>();

        foreach (var (page, variant) in await GetVariantsAsync(pageId, culture))
        {
            var document = CmsHtml.Parse(variant.DraftHtml);
            var body = document.Body;
            if (body == null)
            {
                continue;
            }

            foreach (var image in body.QuerySelectorAll("img").Where(i => !i.HasAttribute("alt")))
            {
                findings.Add(Finding(page, variant, "ImageWithoutAlt", ElementRef(image)));
            }

            var headings = body.QuerySelectorAll("h1,h2,h3,h4,h5,h6")
                .Where(h => !CmsHtml.IsInsideBlock(h))
                .ToList();
            var h1Count = headings.Count(h => h.LocalName == "h1");
            if ((page.Kind is PageKind.Page or PageKind.Post) && h1Count == 0)
            {
                findings.Add(Finding(page, variant, "MissingH1", null));
            }
            else if (h1Count > 1)
            {
                findings.Add(Finding(page, variant, "MultipleH1", h1Count.ToString(CultureInfo.InvariantCulture)));
            }

            var previous = 0;
            foreach (var heading in headings)
            {
                var level = heading.LocalName[1] - '0';
                if (previous > 0 && level > previous + 1)
                {
                    findings.Add(Finding(page, variant, "SkippedHeadingLevel", $"h{previous} -> h{level}: {ElementRef(heading)}"));
                }

                previous = level;
            }

            foreach (var control in body.QuerySelectorAll("a,button").Where(IsWithoutAccessibleName))
            {
                findings.Add(Finding(page, variant, control.LocalName == "a" ? "EmptyLink" : "EmptyButton", ElementRef(control)));
            }
        }

        return new
        {
            FindingCount = findings.Count,
            Findings = findings.Take(MaxFindings).ToList(),
            LowContrastTokens = FindLowContrastTokens(settings.DesignTokens)
        };
    }

    [SufiAiMcpTool(SufiCMSHooshvareKeys.Tools.PerformanceAudit,
        "Checks site performance risks: site stylesheet size, stylesheet classes no page uses, large page CSS or JS, and large images used by pages. " +
        "Use cms.propose_css_cleanup to offer a cleaned stylesheet.", ReadOnly = true, Effect = AgentActionEffect.Read)]
    public virtual async Task<object> PerformanceAuditAsync()
    {
        var settings = await SiteSettingsProvider.GetOrCreateAsync();
        var variants = await GetVariantsAsync(null, null);

        var usedClasses = new HashSet<string>(StringComparer.Ordinal);
        var pageFindings = new List<object>();
        foreach (var (page, variant) in variants)
        {
            var body = CmsHtml.Parse(variant.DraftHtml).Body;
            if (body != null)
            {
                foreach (var element in body.QuerySelectorAll("[class]"))
                {
                    usedClasses.UnionWith(element.ClassList);
                }
            }

            var cssBytes = variant.DraftCss?.Length ?? 0;
            var jsBytes = variant.DraftJs?.Length ?? 0;
            if (cssBytes > LargeCssBytes / 4 || jsBytes > LargeCssBytes / 4)
            {
                pageFindings.Add(new { page.Id, page.Slug, variant.Culture, CssBytes = cssBytes, JsBytes = jsBytes });
            }
        }

        var unusedClasses = CmsStyleGuard.ReadClasses(settings.DraftCss)
            .Where(c => !usedClasses.Contains(c))
            .OrderBy(c => c, StringComparer.Ordinal)
            .ToList();

        var mediaIds = variants
            .SelectMany(v => CmsHtml.ExtractMediaIds(v.Variant.DraftHtml))
            .Distinct()
            .ToList();
        var largeImages = mediaIds.Count == 0
            ? new List<object>()
            : (await FileItemRepository.GetListAsync(f => mediaIds.Contains(f.Id)))
                .Where(f => f.Size > LargeImageBytes || (f.Width ?? 0) > LargeImageWidth)
                .OrderByDescending(f => f.Size)
                .Take(50)
                .Select(f => (object)new { FileId = f.Id, Name = f.OriginalName ?? f.Name, f.Size, f.Width, f.Height, f.MimeType })
                .ToList();

        var siteCssBytes = settings.DraftCss?.Length ?? 0;
        return new
        {
            SiteCssBytes = siteCssBytes,
            SiteCssIsLarge = siteCssBytes > LargeCssBytes,
            UnusedClassCount = unusedClasses.Count,
            UnusedClasses = unusedClasses.Take(MaxFindings).ToList(),
            PagesWithLargeAssets = pageFindings.Take(50).ToList(),
            LargeImages = largeImages
        };
    }

    [SufiAiMcpTool(SufiCMSHooshvareKeys.Tools.AnalyticsSummary,
        "Returns page views, clicks and scroll events for the last N days (default 30) with a daily timeline and top pages. " +
        "Compare with the previous period by calling again with a larger range. Pass route to focus on one page.", ReadOnly = true, Effect = AgentActionEffect.Read)]
    [Authorize(CMSPermissions.Analytics.Default)]
    public virtual async Task<object> AnalyticsSummaryAsync(int days = 30, string? route = null)
    {
        var range = Math.Clamp(days, 1, 365);
        var to = Clock.Now;
        var dashboard = await AnalyticsAppService.GetDashboardAsync(new GetAnalyticsDashboardInput
        {
            From = to.AddDays(-range),
            To = to,
            Route = route,
            MaxResultCount = 20
        });

        return new
        {
            Days = range,
            dashboard.TotalViews,
            dashboard.TotalClicks,
            dashboard.TotalScrolls,
            Timeline = dashboard.Timeline.Select(p => new { Day = p.PeriodStart.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), p.Views, p.Clicks, p.Scrolls }).ToList(),
            TopPages = dashboard.TopPages.Select(p => new { p.PageId, p.Route, p.Views, p.Clicks, p.Scrolls }).ToList()
        };
    }

    [SufiAiMcpTool(SufiCMSHooshvareKeys.Tools.EngagementPending,
        "Lists comments waiting for moderation with author and text. Use cms.engagement.draft_reply to prepare a reply; " +
        "approving or rejecting is done by the user on the Engagement page.", ReadOnly = true, Effect = AgentActionEffect.Read)]
    [Authorize(CMSPermissions.Engagement.Moderate)]
    public virtual async Task<object> EngagementPendingAsync()
    {
        var comments = await ModerationAppService.GetPendingCommentsAsync();
        return comments
            .OrderBy(c => c.CreationTime)
            .Take(50)
            .Select(c => new { c.Id, c.AuthorName, c.Body, c.CreationTime })
            .ToList();
    }

    protected virtual async Task<List<(Page Page, PageVariant Variant)>> GetVariantsAsync(Guid? pageId, string? culture)
    {
        List<Page> pages;
        if (pageId.HasValue)
        {
            var page = await PageRepository.GetAsync(pageId.Value, includeDetails: true);
            pages = new List<Page> { page };
        }
        else
        {
            pages = (await PageRepository.GetFilteredListAsync(new PageListFilter(), maxResultCount: MaxAuditedPages, includeDetails: true))
                .Where(p => p.Kind is PageKind.Page or PageKind.Post or PageKind.Partial)
                .ToList();
        }

        return pages
            .SelectMany(p => p.Variants
                .Where(v => string.IsNullOrWhiteSpace(culture) || string.Equals(v.Culture, culture, StringComparison.OrdinalIgnoreCase))
                .Select(v => (p, v)))
            .ToList();
    }

    protected static object Finding(Page page, PageVariant variant, string code, string? detail) => new
    {
        PageId = page.Id,
        page.Slug,
        variant.Culture,
        Code = code,
        Detail = detail
    };

    protected static string ElementRef(IElement element)
    {
        var id = element.GetAttribute("data-cms-id");
        if (!string.IsNullOrWhiteSpace(id))
        {
            return "data-cms-id=" + id;
        }

        var html = element.OuterHtml;
        return html.Length <= 160 ? html : html[..160];
    }

    protected static bool IsWithoutAccessibleName(IElement element)
    {
        if (!string.IsNullOrWhiteSpace(element.GetAttribute("aria-label")) ||
            !string.IsNullOrWhiteSpace(element.GetAttribute("aria-labelledby")) ||
            !string.IsNullOrWhiteSpace(element.GetAttribute("title")))
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(element.TextContent))
        {
            return false;
        }

        return !element.QuerySelectorAll("img[alt]").Any(i => !string.IsNullOrWhiteSpace(i.GetAttribute("alt")));
    }

    protected static List<object> FindLowContrastTokens(string? designTokensJson)
    {
        var colors = ReadColorTokens(designTokensJson);
        var foregrounds = colors.Where(c => IsForegroundName(c.Key)).ToList();
        var backgrounds = colors.Where(c => IsBackgroundName(c.Key)).ToList();
        var result = new List<object>();

        foreach (var foreground in foregrounds)
        {
            foreach (var background in backgrounds)
            {
                var ratio = ContrastRatio(foreground.Value, background.Value);
                if (ratio < MinTextContrast)
                {
                    result.Add(new
                    {
                        Foreground = foreground.Key,
                        Background = background.Key,
                        Ratio = Math.Round(ratio, 2)
                    });
                }
            }
        }

        return result.Take(30).ToList();

        static bool IsForegroundName(string name) =>
            name.Contains("text", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("foreground", StringComparison.OrdinalIgnoreCase) ||
            name.EndsWith("-fg", StringComparison.OrdinalIgnoreCase);

        static bool IsBackgroundName(string name) =>
            name.Contains("background", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("surface", StringComparison.OrdinalIgnoreCase) ||
            name.EndsWith("-bg", StringComparison.OrdinalIgnoreCase);
    }

    protected static Dictionary<string, (double R, double G, double B)> ReadColorTokens(string? json)
    {
        var colors = new Dictionary<string, (double, double, double)>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(json))
        {
            return colors;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            Collect(document.RootElement);
        }
        catch (JsonException)
        {
        }

        return colors;

        void Collect(JsonElement element)
        {
            if (element.ValueKind != JsonValueKind.Object)
            {
                return;
            }

            foreach (var property in element.EnumerateObject())
            {
                if (property.Name.StartsWith("--", StringComparison.Ordinal) &&
                    property.Value.ValueKind == JsonValueKind.String &&
                    TryParseHex(property.Value.GetString(), out var rgb))
                {
                    colors[property.Name] = rgb;
                }

                Collect(property.Value);
            }
        }
    }

    protected static bool TryParseHex(string? value, out (double R, double G, double B) rgb)
    {
        rgb = default;
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed[0] != '#')
        {
            return false;
        }

        var hex = trimmed[1..];

        if (hex.Length == 3)
        {
            hex = string.Concat(hex.Select(c => new string(c, 2)));
        }

        if (hex.Length != 6 || !int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var number))
        {
            return false;
        }

        rgb = ((number >> 16) & 0xFF, (number >> 8) & 0xFF, number & 0xFF);
        return true;
    }

    protected static double ContrastRatio((double R, double G, double B) a, (double R, double G, double B) b)
    {
        var la = Luminance(a);
        var lb = Luminance(b);
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);

        static double Luminance((double R, double G, double B) c) =>
            0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);

        static double Channel(double value)
        {
            var s = value / 255d;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }
    }

    private static readonly IEqualityComparer<(string Culture, string Title)> TupleComparer =
        EqualityComparer<(string Culture, string Title)>.Create(
            (x, y) => string.Equals(x.Culture, y.Culture, StringComparison.OrdinalIgnoreCase) &&
                      string.Equals(x.Title, y.Title, StringComparison.OrdinalIgnoreCase),
            x => HashCode.Combine(x.Culture.ToLowerInvariant(), x.Title.ToLowerInvariant()));
}
