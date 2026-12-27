using Microsoft.Extensions.Caching.Distributed;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Search;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.Menus.Menus;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;

public class KBPublicSearchHtmlTests
{
    [Fact]
    public async Task Public_search_renders_html_and_names_the_category()
    {
        var projectId = Guid.NewGuid();
        var categoryId = Guid.NewGuid();
        var article = new KBArticle(Guid.NewGuid(), projectId, categoryId);
        article.AddTranslation(Guid.NewGuid(), "fa", "نمای پشتیبانی", "support", "<p>مقاله مرتبط پشتیبانی</p><script>alert(1)</script>");
        article.Publish(DateTime.UtcNow);

        var articles = Substitute.For<IKBArticleRepository>();
        articles.GetListWithTranslationsAsync(Arg.Any<CancellationToken>()).Returns(new List<KBArticle> { article });
        var projects = Substitute.For<IHelpDeskProjectRepository>();
        var project = new HelpDeskProject(projectId, "Knowledge base", "kb");
        project.SetIsKnowledgeBasePublic(true);
        project.SetLanguages(new[]
        {
            new HelpDeskProjectLanguageDto { LanguageCode = "fa", DisplayName = "fa" }
        });
        project.SetDefaultLanguage("fa");
        projects.GetListAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(new List<HelpDeskProject> { project });

        var menus = Substitute.For<IMenuItemRepository>();
        menus.FindAsync(categoryId, Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(new MenuItem(categoryId, Guid.NewGuid(), "support", "پشتیبانی", "support"));

        var service = new KBSearchAppService(articles, projects, new DictionaryCache(), menus);
        var lazy = Substitute.For<IAbpLazyServiceProvider>();
        var tenant = Substitute.For<ICurrentTenant>();
        tenant.Id.Returns((Guid?)null);
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(new DateTime(2026, 11, 19, 0, 0, 0, DateTimeKind.Utc));
        lazy.LazyGetRequiredService<ICurrentTenant>().Returns(tenant);
        lazy.LazyGetRequiredService<IClock>().Returns(clock);
        service.LazyServiceProvider = lazy;

        var result = await service.SearchWithFacetsAsync(new KBSearchInput
        {
            ProjectId = projectId,
            LanguageCode = "fa",
            Query = "پشتیبانی",
            PublicOnly = true,
            IncludeFacets = true,
            MaxResultCount = 20
        });

        var item = result.Items.Single();
        item.Snippet.ShouldNotBeNull();
        item.Snippet.ShouldContain("<p>");
        item.Snippet.ShouldContain("<mark>");
        item.Snippet.ShouldNotContain("<script");
        item.Snippet.ShouldNotContain("&lt;p&gt;");
        var category = result.Facets.Single(facet => facet.Name == "category").Values.Single();
        category.Value.ShouldBe(categoryId.ToString());
        category.DisplayName.ShouldBe("پشتیبانی");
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
