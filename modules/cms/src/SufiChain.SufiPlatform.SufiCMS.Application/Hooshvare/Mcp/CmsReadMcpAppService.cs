using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiCMS.Blocks;
using SufiChain.SufiPlatform.SufiCMS.Html;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using SufiChain.SufiPlatform.SufiCMS.Media;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.Permissions;
using SufiChain.SufiPlatform.SufiCMS.Site;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCMS.Hooshvare.Mcp;

/// <summary>
/// Read-only CMS tools shared by SiteBuilder, Writer and SiteOps. Results are compact so section-level
/// work stays small; full HTML is only returned for one section at a time.
/// </summary>
[Authorize(CMSPermissions.Pages.Default)]
public class CmsReadMcpAppService : SufiApplicationService
{
    private const int MaxListResults = 100;

    protected CmsSiteSettingsProvider SiteSettingsProvider => LazyServiceProvider.LazyGetRequiredService<CmsSiteSettingsProvider>();
    protected ICmsBlockRegistry BlockRegistry => LazyServiceProvider.LazyGetRequiredService<ICmsBlockRegistry>();
    protected IPageAppService PageAppService => LazyServiceProvider.LazyGetRequiredService<IPageAppService>();
    protected ICmsPageTagAppService TagAppService => LazyServiceProvider.LazyGetRequiredService<ICmsPageTagAppService>();
    protected ICmsMediaAppService MediaAppService => LazyServiceProvider.LazyGetRequiredService<ICmsMediaAppService>();
    protected CmsSectionEditor SectionEditor => LazyServiceProvider.LazyGetRequiredService<CmsSectionEditor>();

    public CmsReadMcpAppService()
    {
        LocalizationResource = typeof(SufiCMSResource);
    }

    [SufiAiMcpTool(SufiCMSHooshvareKeys.Tools.GetSiteContext,
        "Call first in every turn that writes HTML or CSS. Returns the design tokens (CSS custom properties), design notes, " +
        "the CSS classes defined by the site stylesheet, enabled cultures with direction, and whether page-level styles are allowed. " +
        "Use the returned tokens for color, type, spacing, and radius. Do not invent token names, colors, or fonts. " +
        "Layout properties such as grid, flex, gap, and width are allowed. A new class is allowed only when the same page CSS defines it.", ReadOnly = true, Effect = AgentActionEffect.Read)]
    public virtual async Task<object> GetSiteContextAsync()
    {
        var settings = await SiteSettingsProvider.GetOrCreateAsync();
        return new
        {
            settings.DesignTokens,
            settings.DesignNotes,
            Classes = CmsStyleGuard.ReadClasses(settings.DraftCss).OrderBy(x => x, StringComparer.Ordinal).ToList(),
            Tokens = CmsStyleGuard.ReadTokenNames(settings.DesignTokens).OrderBy(x => x, StringComparer.Ordinal).ToList(),
            settings.AllowPageLevelStyles,
            settings.DefaultCulture,
            Cultures = settings.GetEnabledCultures()
                .Select(c => new { Name = c, IsRightToLeft = SiteSettings.IsRightToLeft(c) })
                .ToList(),
            settings.HeaderPartialId,
            settings.FooterPartialId,
            Rules = "Use logical CSS properties (margin-inline-start, padding-inline, inset-inline-end, text-align: start). " +
                    "Mark every top-level section with a <section> or <header>/<footer> element. Blocks are written as " +
                    "<cms-block name=\"...\" attr=\"value\"></cms-block> using cms.list_blocks names and parameters only."
        };
    }

    [SufiAiMcpTool(SufiCMSHooshvareKeys.Tools.ListBlocks,
        "Lists the dynamic blocks that can be placed in page HTML as <cms-block name=\"...\">, with their parameters and allowed values. " +
        "Use only these names and parameters; unknown blocks are dropped. When a parameter has AllowedValues (for example the form block's form key), " +
        "write one Value from that list. When that list is empty, do not insert the block; tell the user what is missing.", ReadOnly = true, Effect = AgentActionEffect.Read)]
    public virtual async Task<object> ListBlocksAsync()
    {
        var allowedValues = await GetAllowedBlockValuesAsync();
        var blocks = BlockRegistry.GetAll()
            .Select(b => new
            {
                b.Name,
                Description = L[b.DescriptionKey].Value,
                b.Category,
                b.IsInteractive,
                Parameters = b.Parameters.Select(p => new
                {
                    p.Name,
                    Kind = p.Kind.ToString(),
                    p.Required,
                    p.DefaultValue,
                    p.Options,
                    AllowedValues = allowedValues.TryGetValue(p.Kind, out var values) ? values : null
                }).ToList()
            })
            .ToList();
        return blocks;
    }

    /// <summary>
    /// sufi-chain#340: the form block needs a form key and no tool listed forms, so SiteBuilder could not add a
    /// contact form and claimed a technical problem. Sources run as the current user and tenant; a failing source
    /// (for example no Forms permission) yields an empty list.
    /// </summary>
    protected virtual async Task<Dictionary<CmsBlockParameterKind, List<CmsBlockParameterValue>>> GetAllowedBlockValuesAsync()
    {
        var result = new Dictionary<CmsBlockParameterKind, List<CmsBlockParameterValue>>();
        foreach (var source in LazyServiceProvider.LazyGetRequiredService<IEnumerable<ICmsBlockParameterValueSource>>())
        {
            try
            {
                result[source.Kind] = (await source.GetValuesAsync()).ToList();
            }
            catch (Exception exception)
            {
                Logger.LogWarning(exception, "CMS block values for {Kind} could not be listed.", source.Kind);
                result[source.Kind] = new List<CmsBlockParameterValue>();
            }
        }

        return result;
    }

    [SufiAiMcpTool(SufiCMSHooshvareKeys.Tools.ListPages,
        "Lists pages, posts, templates and partials with id, slug, title, cultures and status. Call this as soon as the person asks for a list. kind is optional; omit it to return every kind. Do not ask them to choose a kind first. When they name one kind, pass Page, Post, Template, or Partial.", ReadOnly = true, Effect = AgentActionEffect.Read)]
    public virtual async Task<object> ListPagesAsync(string? kind = null, string? filter = null, bool? sectionTemplatesOnly = null)
    {
        var result = await PageAppService.GetListAsync(new GetPagesInput
        {
            Kind = Enum.TryParse<PageKind>(kind, true, out var parsedKind) ? parsedKind : null,
            Filter = filter,
            IsSectionTemplate = sectionTemplatesOnly,
            MaxResultCount = MaxListResults
        });

        return new
        {
            result.TotalCount,
            Items = result.Items.Select(p => new
            {
                p.Id,
                Kind = p.Kind.ToString(),
                p.Slug,
                p.Title,
                p.Cultures,
                Status = p.Status.ToString(),
                p.HasUnpublishedChanges,
                p.IsSectionTemplate
            }).ToList()
        };
    }

    [SufiAiMcpTool(SufiCMSHooshvareKeys.Tools.GetPage,
        "Returns one page variant: title, SEO fields, and the section outline (section ids, headings, blocks) of the current draft. " +
        "HasPageCss means the page has a stylesheet, and that authored sheet is copied to every language, including font-family, direction, and left/right. " +
        "Use cms.get_section to read a section's HTML before patching it. Omit culture for the page default.", ReadOnly = true, Effect = AgentActionEffect.Read)]
    public virtual async Task<object> GetPageAsync(Guid pageId, string? culture = null)
    {
        var page = await PageAppService.GetAsync(pageId);
        var variant = FindVariant(page, culture);
        return new
        {
            page.Id,
            Kind = page.Kind.ToString(),
            page.Slug,
            page.DefaultCulture,
            Cultures = page.Variants.Select(v => v.Culture).ToList(),
            variant.Culture,
            variant.IsRightToLeft,
            Title = CmsSeedTitles.Localize(L, variant.Title),
            variant.Excerpt,
            variant.MetaTitle,
            variant.MetaDescription,
            variant.SourceCulture,
            variant.SourceChangedSinceTranslation,
            variant.IsPublished,
            variant.HasUnpublishedChanges,
            HasPageCss = !string.IsNullOrWhiteSpace(variant.DraftCss),
            Outline = SectionEditor.GetOutline(variant.DraftHtml)
        };
    }

    [SufiAiMcpTool(SufiCMSHooshvareKeys.Tools.GetSection,
        "Returns the HTML of one section of a page draft by its section id (from cms.get_page). Keep its structure, classes and data-cms-* attributes when you patch it.", ReadOnly = true, Effect = AgentActionEffect.Read)]
    public virtual async Task<object> GetSectionAsync(Guid pageId, string sectionId, string? culture = null)
    {
        var page = await PageAppService.GetAsync(pageId);
        var variant = FindVariant(page, culture);
        var html = SectionEditor.GetSection(variant.DraftHtml, sectionId)
                   ?? throw new BusinessException(CMSErrorCodes.SectionNotFound).WithData("sectionId", sectionId);
        return new { page.Id, variant.Culture, SectionId = sectionId, Html = html };
    }

    [SufiAiMcpTool(SufiCMSHooshvareKeys.Tools.ListTags,
        "Lists existing CMS tags. Reuse existing tags before suggesting new ones.", ReadOnly = true, Effect = AgentActionEffect.Read)]
    public virtual async Task<object> ListTagsAsync(string? filter = null)
    {
        var tags = await TagAppService.SearchAsync(new SearchCmsPageTagsInput { Filter = filter, MaxResultCount = MaxListResults });
        return tags.Select(t => new { t.Id, t.Name }).ToList();
    }

    [SufiAiMcpTool(SufiCMSHooshvareKeys.Tools.MediaSearch,
        "Searches the site media library (cms-media) by name, alt text or tag. Always search here before asking the user to upload or proposing image generation. " +
        "Use the returned Url in img src; never use external image URLs.", ReadOnly = true, Effect = AgentActionEffect.Read)]
    [Authorize(CMSPermissions.Media.Default)]
    public virtual async Task<object> MediaSearchAsync(string? filter = null, int maxResults = 20)
    {
        var items = await MediaAppService.SearchAsync(new SearchCmsMediaInput
        {
            Filter = filter,
            MaxResultCount = Math.Clamp(maxResults, 1, 50)
        });
        return items.Select(m => new { m.FileId, m.Name, m.Url, m.Alt, m.Width, m.Height, m.MimeType, m.Tags }).ToList();
    }

    [SufiAiMcpTool(SufiCMSHooshvareKeys.Tools.MediaDescribe,
        "Returns details of one media file: name, url, size, dimensions, alt text, tags and how many pages use it.", ReadOnly = true, Effect = AgentActionEffect.Read)]
    [Authorize(CMSPermissions.Media.Default)]
    public virtual async Task<object> MediaDescribeAsync(Guid fileId)
    {
        return await MediaAppService.GetAsync(fileId);
    }

    [SufiAiMcpTool(SufiCMSHooshvareKeys.Tools.MediaUsage,
        "Lists the pages that use a media file (body, cover or social image).", ReadOnly = true, Effect = AgentActionEffect.Read)]
    [Authorize(CMSPermissions.Media.Default)]
    public virtual async Task<object> MediaUsageAsync(Guid fileId)
    {
        var usage = await MediaAppService.GetUsageAsync(fileId);
        return usage.Select(u => new { u.PageId, Kind = u.Kind.ToString(), u.Slug, u.Title, u.Culture, UsageKind = u.UsageKind.ToString() }).ToList();
    }

    protected static PageVariantDto FindVariant(PageDto page, string? culture)
    {
        var wanted = string.IsNullOrWhiteSpace(culture) ? page.DefaultCulture : culture;
        return page.Variants.FirstOrDefault(v => string.Equals(v.Culture, wanted, StringComparison.OrdinalIgnoreCase))
               ?? throw new BusinessException(CMSErrorCodes.PageVariantNotFound).WithData("culture", wanted ?? string.Empty);
    }
}
