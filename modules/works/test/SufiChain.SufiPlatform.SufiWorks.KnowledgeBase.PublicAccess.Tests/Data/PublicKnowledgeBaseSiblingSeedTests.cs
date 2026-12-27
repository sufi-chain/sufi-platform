using Microsoft.Extensions.Logging;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Data;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Services;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Storage;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.Menus.Menus;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Features;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Data;

public class PublicKnowledgeBaseSiblingSeedTests
{
    [Fact]
    public async Task Related_public_query_sees_the_sibling_for_the_host_and_a_separate_tenant()
    {
        var fixture = new Fixture(knowledgeBaseEnabled: true);
        var tenantId = Guid.Parse("22222222-2222-2222-2222-222222222222");

        await fixture.Seed.SeedAsync(new DataSeedContext(null));
        await fixture.Seed.SeedAsync(new DataSeedContext(tenantId));

        var host = await fixture.RelatedAsync(null);
        var tenant = await fixture.RelatedAsync(tenantId);

        host.ProjectId.ShouldNotBe(tenant.ProjectId);
        host.Items.Count.ShouldBe(1);
        tenant.Items.Count.ShouldBe(1);
        host.Items[0].Title.ShouldBe("مقاله مرتبط پشتیبانی");
        tenant.Items[0].Title.ShouldBe("مقاله مرتبط پشتیبانی");
        host.Items[0].Id.ShouldNotBe(tenant.Items[0].Id);
        host.Items[0].ProjectId.ShouldBe(host.ProjectId);
        fixture.ArticlesFor(null).ShouldAllBe(article =>
            article.Status == ArticleStatus.Published && article.Visibility == ArticleVisibility.Public);
        fixture.ProjectsFor(null).Single().GetIsKnowledgeBasePublic().ShouldBeTrue();
        fixture.ProjectsFor(tenantId).Single().TenantId.ShouldBe(tenantId);
    }

    [Fact]
    public async Task Sibling_lands_in_the_existing_guide_category_without_a_second_project()
    {
        var fixture = new Fixture(knowledgeBaseEnabled: true);
        var guide = new HelpDeskProject(
            Guid.Parse("33333333-3333-3333-3333-333333333333"),
            "Guide",
            HelpDeskVisitorSupport.GuideProjectSlug);
        guide.SetDefaultLanguage("fa");
        guide.AddLanguage(new HelpDeskProjectLanguageDto
        {
            LanguageCode = "fa",
            DisplayName = "فارسی",
            Direction = LanguageDirection.RTL
        });
        fixture.ProjectsFor(null).Add(guide);

        await fixture.Seed.SeedAsync(new DataSeedContext(null));

        fixture.ProjectsFor(null).Count.ShouldBe(1);
        guide.GetIsKnowledgeBasePublic().ShouldBeTrue();
        var related = await fixture.RelatedAsync(null);
        related.ProjectId.ShouldBe(guide.Id);
        related.Items.Single().Title.ShouldBe("مقاله مرتبط پشتیبانی");
    }

    [Fact]
    public async Task Seed_does_nothing_when_knowledge_base_is_off()
    {
        var fixture = new Fixture(knowledgeBaseEnabled: false);

        await fixture.Seed.SeedAsync(new DataSeedContext(null));

        fixture.ArticlesFor(null).ShouldBeEmpty();
    }

    private sealed class Fixture
    {
        private readonly Dictionary<string, List<HelpDeskProject>> _projects = new(StringComparer.Ordinal);
        private readonly Dictionary<string, List<KBArticle>> _articles = new(StringComparer.Ordinal);
        private readonly Dictionary<string, List<Menu>> _menus = new(StringComparer.Ordinal);
        private readonly Dictionary<string, List<MenuItem>> _items = new(StringComparer.Ordinal);
        private readonly ICurrentTenant _current;

        public Fixture(bool knowledgeBaseEnabled)
        {
            _current = new CurrentTenant(AsyncLocalCurrentTenantAccessor.Instance);
            var projects = Substitute.For<IHelpDeskProjectRepository>();
            var articles = Substitute.For<IKBArticleRepository>();
            var menus = Substitute.For<IMenuRepository>();
            var items = Substitute.For<IMenuItemRepository>();
            var features = Substitute.For<IFeatureChecker>();
            features.IsEnabledAsync(HelpDeskFeatures.Names.KnowledgeBase).Returns(knowledgeBaseEnabled);
            var guids = Substitute.For<IGuidGenerator>();
            guids.Create().Returns(_ => Guid.NewGuid());
            var clock = Substitute.For<IClock>();
            clock.Now.Returns(new DateTime(2026, 11, 15, 0, 0, 0, DateTimeKind.Utc));

            projects.FindBySlugAsync(Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call => Projects().FirstOrDefault(project => project.Slug == call.Arg<string>()));
            projects.FindAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call => Projects().FirstOrDefault(project => project.Id == call.Arg<Guid>()));
            projects.InsertAsync(Arg.Any<HelpDeskProject>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    var project = call.Arg<HelpDeskProject>();
                    Projects().Add(project);
                    return project;
                });
            projects.UpdateAsync(Arg.Any<HelpDeskProject>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call => call.Arg<HelpDeskProject>());

            articles.FindBySlugAsync(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    var projectId = call.ArgAt<Guid>(0);
                    var language = call.ArgAt<string>(1);
                    var slug = call.ArgAt<string>(2);
                    return Articles().FirstOrDefault(article =>
                        article.ProjectId == projectId && article.FindTranslation(language)?.Slug == slug);
                });
            articles.GetListWithTranslationsAsync(Arg.Any<CancellationToken>())
                .Returns(_ => Articles().ToList());
            articles.InsertAsync(Arg.Any<KBArticle>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    var article = call.Arg<KBArticle>();
                    Articles().Add(article);
                    return article;
                });
            articles.UpdateAsync(Arg.Any<KBArticle>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call => call.Arg<KBArticle>());

            menus.FindByNameAsync(
                    Arg.Any<string>(),
                    Arg.Any<Guid?>(),
                    Arg.Any<string>(),
                    Arg.Any<Guid?>(),
                    Arg.Any<bool>(),
                    Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    var contextId = call.ArgAt<Guid?>(1);
                    var name = call.ArgAt<string>(2);
                    return Menus().FirstOrDefault(menu => menu.ContextId == contextId && menu.Name == name);
                });
            menus.InsertAsync(Arg.Any<Menu>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    var menu = call.Arg<Menu>();
                    Menus().Add(menu);
                    return menu;
                });

            items.FindBySlugAsync(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<Guid?>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call => Items().FirstOrDefault(item =>
                    item.MenuId == call.ArgAt<Guid>(0) && item.Slug == call.ArgAt<string>(1)));
            items.FindAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call => Items().FirstOrDefault(item => item.Id == call.Arg<Guid>()));
            items.InsertAsync(Arg.Any<MenuItem>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    var item = call.Arg<MenuItem>();
                    Items().Add(item);
                    return item;
                });

            var manager = new KBArticleManager(articles, menus, items, new KBSlugGenerator());
            var lazy = Substitute.For<IAbpLazyServiceProvider>();
            lazy.LazyGetRequiredService<IGuidGenerator>().Returns(guids);
            lazy.LazyGetService(Arg.Any<IGuidGenerator>()).Returns(guids);
            lazy.LazyGetRequiredService<ICurrentTenant>().Returns(_current);
            manager.LazyServiceProvider = lazy;

            Seed = new PublicKnowledgeBaseSiblingDataSeedContributor(
                projects,
                articles,
                menus,
                items,
                manager,
                features,
                _current,
                guids,
                clock);
            Query = new KBArticleAppService(
                articles,
                Substitute.For<IKBArticleVersionRepository>(),
                projects,
                manager,
                new KBStorageManager(
                    projects,
                    Substitute.For<IKBStorageProviderResolver>(),
                    Substitute.For<IKBStoragePolicyChecker>(),
                    clock,
                    Substitute.For<ILogger<KBStorageManager>>()));
        }

        public PublicKnowledgeBaseSiblingDataSeedContributor Seed { get; }

        public KBArticleAppService Query { get; }

        public List<HelpDeskProject> ProjectsFor(Guid? tenantId)
        {
            using (_current.Change(tenantId))
            {
                return Projects();
            }
        }

        public List<KBArticle> ArticlesFor(Guid? tenantId)
        {
            using (_current.Change(tenantId))
            {
                return Articles().ToList();
            }
        }

        public async Task<(Guid ProjectId, IReadOnlyList<KBPublicArticleListDto> Items)> RelatedAsync(Guid? tenantId)
        {
            using (_current.Change(tenantId))
            {
                var project = Projects().Single();
                var primary = Articles().Single(article =>
                    article.FindTranslation("fa")?.Slug == HelpDeskVisitorSupport.ArticleSlug);
                var related = await Query.GetRelatedPublicAsync(project.Id, primary.Id, primary.CategoryId, "fa");
                return (project.Id, related.Items);
            }
        }

        private List<HelpDeskProject> Projects() => Bucket(_projects);

        private List<KBArticle> Articles() => Bucket(_articles);

        private List<Menu> Menus() => Bucket(_menus);

        private List<MenuItem> Items() => Bucket(_items);

        private List<T> Bucket<T>(Dictionary<string, List<T>> store)
        {
            var key = _current.Id?.ToString("N") ?? "host";
            if (!store.TryGetValue(key, out var bucket))
            {
                bucket = [];
                store[key] = bucket;
            }

            return bucket;
        }
    }
}
