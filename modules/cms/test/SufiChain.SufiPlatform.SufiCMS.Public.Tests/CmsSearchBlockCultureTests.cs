using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;
using NSubstitute;
using Shouldly;
using SufiChain.SufiBlazor.Localization;
using SufiChain.SufiPlatform.SufiCMS.Blocks;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using SufiChain.SufiPlatform.SufiCMS.Delivery;
using SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Blocks;
using SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Rendering;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

public class CmsSearchBlockCultureTests
{
    [Fact]
    public async Task Fa_search_block_uses_the_cms_resource_instead_of_english_chrome()
    {
        var localizer = new ResourceLocalizer();
        var services = new ServiceCollection();
        services.AddSingleton<IStringLocalizerFactory>(localizer);
        services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer());
        services.AddSingleton<IJSRuntime>(new UnusedJsRuntime());
        services.AddSingleton(Substitute.For<IPublicCmsAppService>());
        var renderer = new CmsBlockHtmlRenderer(
            services.BuildServiceProvider(),
            NullLoggerFactory.Instance,
            new SearchOnlyRegistry());

        var html = await renderer.RenderAsync(
            """<cms-block name="search"></cms-block>""",
            new CmsBlockRenderContext
            {
                Culture = "fa",
                RequestPath = "/fa/p/missing",
                Site = new CmsSiteDto { DefaultCulture = "fa" }
            });

        var text = System.Net.WebUtility.HtmlDecode(html);
        localizer.ObservedUiCulture.ShouldBe("fa");
        text.ShouldContain("جستجو در این سایت");
        text.ShouldContain("جستجو…");
        text.ShouldContain(">جستجو<");
        text.ShouldNotContain("Search this site");
        text.ShouldNotContain("Search…");
    }

    private sealed class SearchOnlyRegistry : ICmsBlockRegistry
    {
        public IReadOnlyList<CmsBlockDescriptor> GetAll() => [];

        public CmsBlockDescriptor? Find(string name) =>
            string.Equals(name, "search", StringComparison.OrdinalIgnoreCase)
                ? new CmsBlockDescriptor { Name = "search", ComponentType = typeof(SearchBlock) }
                : null;
    }

    private sealed class ResourceLocalizer : IStringLocalizerFactory
    {
        private readonly Dictionary<string, Dictionary<string, string>> _texts = new(StringComparer.OrdinalIgnoreCase);

        public string? ObservedUiCulture { get; private set; }

        public ResourceLocalizer()
        {
            var assembly = typeof(SufiCMSResource).Assembly;
            foreach (var name in assembly.GetManifestResourceNames())
            {
                if (!name.EndsWith(".json", StringComparison.OrdinalIgnoreCase) || !name.Contains(".Localization.Cms.", StringComparison.Ordinal))
                {
                    continue;
                }

                using var stream = assembly.GetManifestResourceStream(name);
                if (stream == null)
                {
                    continue;
                }

                using var document = JsonDocument.Parse(stream);
                var culture = document.RootElement.GetProperty("culture").GetString() ?? "";
                var texts = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (var entry in document.RootElement.GetProperty("texts").EnumerateObject())
                {
                    texts[entry.Name] = entry.Value.GetString() ?? "";
                }

                _texts[culture] = texts;
            }
        }

        public IStringLocalizer Create(Type resourceSource) => new CultureLocalizer(this);

        public IStringLocalizer Create(string baseName, string location) => new CultureLocalizer(this);

        private sealed class CultureLocalizer(ResourceLocalizer owner) : IStringLocalizer
        {
            public LocalizedString this[string name] => Get(name);

            public LocalizedString this[string name, params object[] arguments] => Get(name);

            public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];

            private LocalizedString Get(string name)
            {
                var culture = CultureInfo.CurrentUICulture.Name;
                owner.ObservedUiCulture = culture;
                var language = culture.Split('-')[0];
                if (owner._texts.TryGetValue(culture, out var texts) || owner._texts.TryGetValue(language, out texts))
                {
                    if (texts.TryGetValue(name, out var value))
                    {
                        return new LocalizedString(name, value);
                    }
                }

                return new LocalizedString(name, name, resourceNotFound: true);
            }
        }
    }

    private sealed class KeyLocalizer : IStringLocalizer<SufiBlazorResource>
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] => new(name, name);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }

    private sealed class UnusedJsRuntime : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => new(default(TValue)!);

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
            new(default(TValue)!);
    }
}
