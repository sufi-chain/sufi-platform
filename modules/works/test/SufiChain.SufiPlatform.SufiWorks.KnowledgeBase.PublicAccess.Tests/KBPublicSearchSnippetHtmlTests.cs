using System.Net;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Caching.Distributed;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Search;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.Menus.Menus;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;

/// <summary>
/// HDK-12: public search snippet must render as sanitized HTML (element tags, not escaped text).
/// </summary>
public class KBPublicSearchSnippetHtmlTests
{
    public static IEnumerable<object[]> Bodies()
    {
        yield return new object[]
        {
            "markdown",
            "A short paragraph about QA testing for readers.",
            "QA"
        };
        yield return new object[]
        {
            "html",
            "<p>Hello <b>world</b> of QA testing.</p>",
            "QA"
        };
        yield return new object[]
        {
            "entity-escaped",
            "&lt;p&gt;Hello QA world&lt;/p&gt;",
            "QA"
        };
        yield return new object[]
        {
            "script",
            "<p>Safe QA text</p><script>alert(1)</script><img src=x onerror=alert(1)>",
            "QA"
        };
        yield return new object[]
        {
            "persian",
            "<p>این یک مقاله‌ی گفت‌وگو درباره QA است.</p>",
            "QA"
        };
    }

    [Theory]
    [MemberData(nameof(Bodies))]
    public void BuildSnippet_then_page_render_keeps_html_elements(string caseName, string body, string query)
    {
        var search = CreateSearch();
        var snippet = search.ExposeBuildSnippet(body, query);
        snippet.ShouldNotBeNullOrWhiteSpace(caseName);

        // Same second pass PublicMarkdownViewer uses on HighlightedSnippet.
        var rendered = new KBArticleContentConverter().RenderForReaders(snippet);

        AssertSafeSnippet(caseName, rendered, query);
        if (caseName == "script")
        {
            rendered.ShouldNotContain("<script");
            rendered.ShouldNotContain("onerror");
        }

        if (caseName == "persian")
        {
            rendered.ShouldContain("گفت‌وگو");
        }
    }

    [Fact]
    public void Entity_escaped_storage_becomes_real_paragraph_before_highlight()
    {
        var rendered = new KBArticleContentConverter().RenderForReaders("&lt;p&gt;Hello QA world&lt;/p&gt;");
        rendered.ShouldContain("<p>");
        rendered.ShouldNotContain("&lt;p&gt;");
        rendered.ShouldContain("Hello QA world");
    }

    private static void AssertSafeSnippet(string caseName, string rendered, string query)
    {
        rendered.Contains("<p>", StringComparison.Ordinal).ShouldBeTrue(caseName + " must keep a <p> element");
        rendered.Contains("&lt;p&gt;", StringComparison.Ordinal).ShouldBeFalse(caseName + " must not show escaped <p>");
        rendered.Contains("<mark>", StringComparison.OrdinalIgnoreCase).ShouldBeTrue(caseName + " must highlight the query");
        rendered.Contains("</mark>", StringComparison.OrdinalIgnoreCase).ShouldBeTrue(caseName);

        var visible = WebUtility.HtmlDecode(Regex.Replace(rendered, "<[^>]+>", " "));
        visible.Contains("<p>", StringComparison.Ordinal).ShouldBeFalse(caseName + " visible text must not show raw tags");
        visible.Contains(query, StringComparison.OrdinalIgnoreCase).ShouldBeTrue(caseName);
    }

    private static TestableSearch CreateSearch()
    {
        var articles = Substitute.For<IKBArticleRepository>();
        var projects = Substitute.For<IHelpDeskProjectRepository>();
        var menus = Substitute.For<IMenuItemRepository>();
        var service = new TestableSearch(articles, projects, new DictionaryCache(), menus);
        var lazy = Substitute.For<IAbpLazyServiceProvider>();
        var tenant = Substitute.For<ICurrentTenant>();
        tenant.Id.Returns((Guid?)null);
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(new DateTime(2026, 11, 22, 0, 0, 0, DateTimeKind.Utc));
        lazy.LazyGetRequiredService<ICurrentTenant>().Returns(tenant);
        lazy.LazyGetRequiredService<IClock>().Returns(clock);
        service.LazyServiceProvider = lazy;
        return service;
    }

    private sealed class TestableSearch : KBSearchAppService
    {
        public TestableSearch(
            IKBArticleRepository articles,
            IHelpDeskProjectRepository projects,
            IDistributedCache cache,
            IMenuItemRepository menus)
            : base(articles, projects, cache, menus)
        {
        }

        public string? ExposeBuildSnippet(string content, string query) => BuildSnippet(content, query);
    }

    private sealed class DictionaryCache : IDistributedCache
    {
        public byte[]? Get(string key) => null;
        public Task<byte[]?> GetAsync(string key, CancellationToken token = default) => Task.FromResult<byte[]?>(null);
        public void Refresh(string key) { }
        public Task RefreshAsync(string key, CancellationToken token = default) => Task.CompletedTask;
        public void Remove(string key) { }
        public Task RemoveAsync(string key, CancellationToken token = default) => Task.CompletedTask;
        public void Set(string key, byte[] value, DistributedCacheEntryOptions options) { }
        public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default) => Task.CompletedTask;
    }
}
