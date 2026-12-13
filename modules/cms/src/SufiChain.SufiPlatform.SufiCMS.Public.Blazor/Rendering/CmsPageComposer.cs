using Microsoft.Extensions.Caching.Memory;
using SufiChain.SufiPlatform.Content.Rendering;
using SufiChain.SufiPlatform.SufiCMS.Blocks;
using SufiChain.SufiPlatform.SufiCMS.Delivery;
using SufiChain.SufiPlatform.SufiCMS.Html;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Rendering;

/// <summary>
/// Turns page markup into render segments: merges the template's <c>page.content</c> slot, sanitizes with the
/// <see cref="HtmlSanitizerPolicies.CmsPage"/> policy, and splits out <c>&lt;cms-block&gt;</c> references.
/// Results are memory-cached by variant and content hash, so published pages are composed once per change.
/// </summary>
public class CmsPageComposer : ISingletonDependency
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(30);

    protected IHtmlSanitizer Sanitizer { get; }
    protected IMemoryCache Cache { get; }

    public CmsPageComposer(IHtmlSanitizer sanitizer, IMemoryCache cache)
    {
        Sanitizer = sanitizer;
        Cache = cache;
    }

    public virtual IReadOnlyList<CmsHtmlSegment> Compose(CmsPublishedPageDto page, CmsPublishedPageDto? template = null)
    {
        if (string.IsNullOrEmpty(page.Hash) || (template != null && string.IsNullOrEmpty(template.Hash)))
        {
            return Build(page.Html, template?.Html);
        }

        var key = $"sufi-cms:compose:{page.VariantId:N}:{page.Hash}:{template?.VariantId:N}:{template?.Hash}";
        return Cache.GetOrCreate(key, entry =>
        {
            entry.SlidingExpiration = CacheDuration;
            entry.Size = 1;
            return Build(page.Html, template?.Html);
        })!;
    }

    protected virtual IReadOnlyList<CmsHtmlSegment> Build(string pageHtml, string? templateHtml)
    {
        var merged = CmsBlockMarkup.MergeTemplate(templateHtml, pageHtml);
        return CmsBlockMarkup.Split(merged, html =>
        {
            var shielded = CmsInlineDataUris.Shield(html);
            return shielded.Restore(Sanitizer.Sanitize(shielded.Html, HtmlSanitizerPolicies.CmsPage));
        });
    }
}
