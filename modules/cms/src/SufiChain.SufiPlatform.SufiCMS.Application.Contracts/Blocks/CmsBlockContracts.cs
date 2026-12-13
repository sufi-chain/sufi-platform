using SufiChain.SufiPlatform.SufiCMS.Delivery;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCMS.Blocks
{
    public enum CmsBlockParameterKind
    {
        Text = 0,
        Number = 1,
        Boolean = 2,
        Select = 3,
        PageSlug = 4,
        Tag = 5,
        FormId = 6,
        MenuId = 7,
        PartialId = 8
    }

    public class CmsBlockParameterDescriptor
    {
        public string Name { get; set; } = string.Empty;
        public CmsBlockParameterKind Kind { get; set; }
        public bool Required { get; set; }
        public string? DefaultValue { get; set; }
        public List<string> Options { get; set; } = new List<string>();

        /// <summary>SufiCMS localization key for the parameter label.</summary>
        public string DisplayNameKey { get; set; } = string.Empty;
    }

    /// <summary>
    /// A server-rendered component that pages reference with <c>&lt;cms-block name="..."&gt;</c>.
    /// Other modules (for example a future Store) register blocks through <see cref="ICmsBlockProvider"/>.
    /// </summary>
    public class CmsBlockDescriptor
    {
        public string Name { get; set; } = string.Empty;
        public string DisplayNameKey { get; set; } = string.Empty;
        public string DescriptionKey { get; set; } = string.Empty;
        public string Category { get; set; } = "Content";

        /// <summary>
        /// Razor component rendered for the block. It receives <see cref="CmsBlockComponentParameters.Attributes"/>
        /// (<c>Dictionary&lt;string, string&gt;</c>, the tag attributes without <c>name</c>) and
        /// <see cref="CmsBlockComponentParameters.Context"/> (<see cref="CmsBlockRenderContext"/>).
        /// </summary>
        public Type? ComponentType { get; set; }

        /// <summary>Interactive islands render with an interactive render mode inside a static page.</summary>
        public bool IsInteractive { get; set; }

        public List<CmsBlockParameterDescriptor> Parameters { get; set; } = new List<CmsBlockParameterDescriptor>();
    }

    public interface ICmsBlockProvider
    {
        IEnumerable<CmsBlockDescriptor> GetBlocks();
    }

    public interface ICmsBlockRegistry
    {
        IReadOnlyList<CmsBlockDescriptor> GetAll();
        CmsBlockDescriptor? Find(string name);
    }

    public class CmsBlockRegistry : ICmsBlockRegistry, ISingletonDependency
    {
        private readonly Lazy<Dictionary<string, CmsBlockDescriptor>> _blocks;

        public CmsBlockRegistry(IEnumerable<ICmsBlockProvider> providers)
        {
            _blocks = new Lazy<Dictionary<string, CmsBlockDescriptor>>(() =>
            {
                var map = new Dictionary<string, CmsBlockDescriptor>(StringComparer.OrdinalIgnoreCase);
                foreach (var block in providers.SelectMany(p => p.GetBlocks()))
                {
                    // Later providers override earlier ones, so a module can replace a core block.
                    map[block.Name] = block;
                }

                return map;
            });
        }

        public IReadOnlyList<CmsBlockDescriptor> GetAll() => _blocks.Value.Values.OrderBy(b => b.Category).ThenBy(b => b.Name).ToList();

        public CmsBlockDescriptor? Find(string name) =>
            !string.IsNullOrWhiteSpace(name) && _blocks.Value.TryGetValue(name, out var block) ? block : null;
    }

    public class CmsBlockReferenceDto
    {
        public string Name { get; set; } = string.Empty;
        public Dictionary<string, string> Attributes { get; set; } = new Dictionary<string, string>();
    }

    public static class CmsBlockComponentParameters
    {
        public const string Attributes = "Attributes";
        public const string Context = "Context";
    }

    public class CmsBlockRenderContext
    {
        public CmsSiteDto Site { get; set; } = new CmsSiteDto();
        public CmsPublishedPageDto? Page { get; set; }
        public string Culture { get; set; } = string.Empty;
        public string? RequestPath { get; set; }
        public Dictionary<string, string?> Query { get; set; } = new Dictionary<string, string?>();

        /// <summary>
        /// Delivery-bundle menu tree for headless hosts. When set, <c>menu</c> blocks render from this
        /// instead of calling the Menus HTTP API (which PublicHost does not proxy).
        /// </summary>
        public List<CmsDeliveryMenuNodeDto> Menu { get; set; } = new List<CmsDeliveryMenuNodeDto>();

        /// <summary>Draft rendering (admin preview or share link); blocks must not record analytics or accept input.</summary>
        public bool IsPreview { get; set; }

        /// <summary>
        /// The visitor is already signed in. Static HTML rendering has no cascading
        /// <c>HttpContext</c>, so the public host sets this from the request principal.
        /// </summary>
        public bool IsAuthenticated { get; set; }

        /// <summary>Display name for <see cref="IsAuthenticated"/> when the renderer has no claims principal.</summary>
        public string? AccountName { get; set; }

        /// <summary>A lighter copy for interactive islands, whose parameters are serialized into the page.</summary>
        public CmsBlockRenderContext ForIsland()
        {
            return new CmsBlockRenderContext
            {
                Site = new CmsSiteDto
                {
                    DefaultCulture = Site.DefaultCulture,
                    Cultures = Site.Cultures,
                    CookieConsentEnabled = Site.CookieConsentEnabled,
                    Identity = Site.Identity
                },
                Page = Page == null
                    ? null
                    : new CmsPublishedPageDto
                    {
                        Id = Page.Id,
                        VariantId = Page.VariantId,
                        Kind = Page.Kind,
                        Slug = Page.Slug,
                        Culture = Page.Culture,
                        IsRightToLeft = Page.IsRightToLeft,
                        Url = Page.Url,
                        Title = Page.Title,
                        AuthorUserId = Page.AuthorUserId,
                        IsPreview = Page.IsPreview
                    },
                Culture = Culture,
                RequestPath = RequestPath,
                Query = Query,
                Menu = Menu,
                IsPreview = IsPreview,
                IsAuthenticated = IsAuthenticated,
                AccountName = AccountName
            };
        }
    }

    /// <summary>Renders <c>&lt;cms-block&gt;</c> tags to HTML outside a Blazor page (headless delivery with <c>renderBlocks</c>).</summary>
    public interface ICmsBlockHtmlRenderer
    {
        Task<string> RenderAsync(string html, CmsBlockRenderContext context);
    }

    /// <summary>A run of page markup, or a block to render in its place.</summary>
    public class CmsHtmlSegment
    {
        public string? Html { get; set; }
        public CmsBlockReferenceDto? Block { get; set; }
    }

    /// <summary>Lightweight <c>&lt;cms-block&gt;</c> tag scanner; stored HTML is serializer output with quoted attributes.</summary>
    public static class CmsBlockMarkup
    {
        private static readonly Regex BlockTag = new Regex(
            @"<cms-block\b(?<attrs>[^>]*?)/?>",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex BlockElement = new Regex(
            @"<cms-block\b(?<attrs>[^>]*?)(?:/>|>[\s\S]*?</cms-block\s*>)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex Attribute = new Regex(
            @"(?<name>[\w:.-]+)\s*=\s*(?:""(?<value>[^""]*)""|'(?<value>[^']*)')",
            RegexOptions.Compiled);

        public static IReadOnlyList<CmsBlockReferenceDto> Find(string? html)
        {
            var result = new List<CmsBlockReferenceDto>();
            if (string.IsNullOrEmpty(html))
            {
                return result;
            }

            foreach (Match tag in BlockTag.Matches(html))
            {
                var reference = ToReference(tag.Groups["attrs"].Value);
                if (reference != null)
                {
                    result.Add(reference);
                }
            }

            return result;
        }

        /// <summary>
        /// Replaces the first <c>page.content</c> block of <paramref name="templateHtml"/> with <paramref name="pageHtml"/>.
        /// A template without the slot renders above the page.
        /// </summary>
        public static string MergeTemplate(string? templateHtml, string? pageHtml)
        {
            if (string.IsNullOrEmpty(templateHtml))
            {
                return pageHtml ?? string.Empty;
            }

            var merged = false;
            var result = BlockElement.Replace(templateHtml, match =>
            {
                var reference = ToReference(match.Groups["attrs"].Value);
                if (merged || reference == null || !string.Equals(reference.Name, CmsBlockNames.PageContent, StringComparison.OrdinalIgnoreCase))
                {
                    return match.Value;
                }

                merged = true;
                return pageHtml ?? string.Empty;
            });

            return merged ? result : templateHtml + (pageHtml ?? string.Empty);
        }

        /// <summary>
        /// Splits markup into HTML runs and block references. <paramref name="transformHtml"/> (for example a sanitizer)
        /// runs once over the markup with the blocks replaced by unguessable text tokens, so authors cannot forge them.
        /// </summary>
        public static IReadOnlyList<CmsHtmlSegment> Split(string? html, Func<string, string>? transformHtml = null)
        {
            var segments = new List<CmsHtmlSegment>();
            if (string.IsNullOrEmpty(html))
            {
                return segments;
            }

            var blocks = new List<CmsBlockReferenceDto>();
            var nonce = Guid.NewGuid().ToString("N");
            var marked = BlockElement.Replace(html, match =>
            {
                var reference = ToReference(match.Groups["attrs"].Value);
                if (reference == null)
                {
                    return string.Empty;
                }

                blocks.Add(reference);
                return "[[cms-block:" + nonce + ":" + (blocks.Count - 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + "]]";
            });

            var output = transformHtml == null ? marked : transformHtml(marked);
            var token = new Regex(Regex.Escape("[[cms-block:" + nonce + ":") + @"(?<index>\d+)\]\]");
            var position = 0;
            foreach (Match match in token.Matches(output))
            {
                AddHtml(segments, output.Substring(position, match.Index - position));
                var index = int.Parse(match.Groups["index"].Value, System.Globalization.CultureInfo.InvariantCulture);
                if (index < blocks.Count)
                {
                    segments.Add(new CmsHtmlSegment { Block = blocks[index] });
                }

                position = match.Index + match.Length;
            }

            AddHtml(segments, output.Substring(position));
            return segments;
        }

        private static void AddHtml(List<CmsHtmlSegment> segments, string html)
        {
            if (!string.IsNullOrWhiteSpace(html))
            {
                segments.Add(new CmsHtmlSegment { Html = html });
            }
        }

        private static CmsBlockReferenceDto? ToReference(string attributeText)
        {
            var attributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (Match attribute in Attribute.Matches(attributeText))
            {
                attributes[attribute.Groups["name"].Value] = System.Net.WebUtility.HtmlDecode(attribute.Groups["value"].Value);
            }

            if (!attributes.TryGetValue(CmsBlockNames.NameAttribute, out var name) || string.IsNullOrWhiteSpace(name))
            {
                return null;
            }

            attributes.Remove(CmsBlockNames.NameAttribute);
            return new CmsBlockReferenceDto { Name = name.Trim(), Attributes = attributes };
        }
    }
}
