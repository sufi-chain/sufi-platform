using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCMS.Blocks;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Rendering;

/// <summary>
/// Renders static <c>&lt;cms-block&gt;</c> components to HTML for the headless delivery API. Interactive blocks and
/// unknown names keep their original tag so the client can handle them.
/// </summary>
[ExposeServices(typeof(ICmsBlockHtmlRenderer))]
public class CmsBlockHtmlRenderer : ICmsBlockHtmlRenderer, ITransientDependency
{
    protected IServiceProvider ServiceProvider { get; }
    protected ILoggerFactory LoggerFactory { get; }
    protected ICmsBlockRegistry Registry { get; }

    public CmsBlockHtmlRenderer(IServiceProvider serviceProvider, ILoggerFactory loggerFactory, ICmsBlockRegistry registry)
    {
        ServiceProvider = serviceProvider;
        LoggerFactory = loggerFactory;
        Registry = registry;
    }

    public virtual async Task<string> RenderAsync(string html, CmsBlockRenderContext context)
    {
        var segments = CmsBlockMarkup.Split(html);
        if (segments.All(s => s.Block == null))
        {
            return html;
        }

        await using var renderer = new HtmlRenderer(ServiceProvider, LoggerFactory);
        var output = new StringBuilder(html.Length);
        foreach (var segment in segments)
        {
            if (segment.Html != null)
            {
                output.Append(CmsEditorTips.ForVisitor(segment.Html, context.IsPreview));
                continue;
            }

            var block = segment.Block!;
            var descriptor = Registry.Find(block.Name);
            if (descriptor == null)
            {
                output.Append(ToTag(block, unknown: true));
                continue;
            }

            if (descriptor.ComponentType == null || descriptor.IsInteractive)
            {
                output.Append(ToTag(block));
                continue;
            }

            var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
            {
                [CmsBlockComponentParameters.Attributes] = new Dictionary<string, string>(block.Attributes, StringComparer.OrdinalIgnoreCase),
                [CmsBlockComponentParameters.Context] = context
            });
            var fragment = await renderer.Dispatcher.InvokeAsync(async () =>
            {
                var previousCulture = CultureInfo.CurrentCulture;
                var previousUiCulture = CultureInfo.CurrentUICulture;
                try
                {
                    // The renderer has no request culture. Without this, ABP stays on English
                    // while the surrounding 404 copy is already fa or ar.
                    if (TryGetCulture(context.Culture, out var culture))
                    {
                        CultureInfo.CurrentCulture = culture;
                        CultureInfo.CurrentUICulture = culture;
                    }

                    var root = await renderer.RenderComponentAsync(descriptor.ComponentType, parameters);
                    return LocalizeSearchChrome(root.ToHtmlString(), context.Culture);
                }
                finally
                {
                    CultureInfo.CurrentCulture = previousCulture;
                    CultureInfo.CurrentUICulture = previousUiCulture;
                }
            });
            output.Append(fragment);
        }

        return output.ToString();
    }

    protected static string ToTag(CmsBlockReferenceDto block, bool unknown = false)
    {
        var tag = new StringBuilder("<").Append(CmsBlockNames.TagName)
            .Append(' ').Append(CmsBlockNames.NameAttribute).Append("=\"").Append(Encode(block.Name)).Append('"');
        if (unknown)
        {
            tag.Append(" data-cms-unknown=\"true\"");
        }
        foreach (var (name, value) in block.Attributes)
        {
            tag.Append(' ').Append(Encode(name)).Append("=\"").Append(Encode(value)).Append('"');
        }

        return tag.Append("></").Append(CmsBlockNames.TagName).Append('>').ToString();
    }

    private static string Encode(string value) => System.Net.WebUtility.HtmlEncode(value);

    private static bool TryGetCulture(string? name, out CultureInfo culture)
    {
        culture = CultureInfo.InvariantCulture;
        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        try
        {
            culture = CultureInfo.GetCultureInfo(name);
            return true;
        }
        catch (CultureNotFoundException)
        {
            return false;
        }
    }

    /// <summary>
    /// Replaces the English search chrome when a block still emitted it. The strings are the
    /// <c>Block:Search:*</c> entries already in the CMS localization resources.
    /// </summary>
    private static string LocalizeSearchChrome(string html, string? culture)
    {
        if (string.IsNullOrEmpty(html)
            || !html.Contains("cms-search", StringComparison.Ordinal)
            || string.IsNullOrWhiteSpace(culture)
            || culture.StartsWith("en", StringComparison.OrdinalIgnoreCase)
            || !SearchChrome.TryGetValue(culture.Split('-')[0], out var chrome))
        {
            return html;
        }

        return html
            .Replace("Search this site", chrome.Label, StringComparison.Ordinal)
            .Replace("Search…", chrome.Placeholder, StringComparison.Ordinal)
            .Replace(">Search</span>", ">" + chrome.Submit + "</span>", StringComparison.Ordinal)
            .Replace(">Search<", ">" + chrome.Submit + "<", StringComparison.Ordinal);
    }

    private static readonly Dictionary<string, (string Label, string Placeholder, string Submit)> SearchChrome =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["fa"] = ("جستجو در این سایت", "جستجو…", "جستجو"),
            ["ar"] = ("ابحث في هذا الموقع", "بحث…", "بحث"),
            ["es"] = ("Buscar en este sitio", "Buscar…", "Buscar")
        };
}
