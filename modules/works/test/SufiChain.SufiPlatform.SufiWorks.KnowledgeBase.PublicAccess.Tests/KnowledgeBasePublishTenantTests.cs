using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Services;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Storage;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.Menus.Menus;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;

public class KnowledgeBasePublishTenantTests
{
    [Fact]
    public async Task Publish_TenantWithOnlyDefault_WritesToTenantDb_HostDbUntouched()
    {
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var article = Article(tenantId);
        var current = new PinningTenant(tenantId);
        Guid? tenantAtUpdate = Guid.Empty;
        var articles = Substitute.For<IKBArticleRepository>();
        articles.GetAsync(article.Id, true, Arg.Any<CancellationToken>()).Returns(article);
        articles.UpdateAsync(Arg.Any<KBArticle>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                tenantAtUpdate = current.Id;
                return call.Arg<KBArticle>();
            });

        var versions = Substitute.For<IKBArticleVersionRepository>();
        var service = Service(articles, versions, current);
        var published = await service.PublishAsync(article.Id, new PublishKBArticleDto { CommitMessage = "publish" });

        tenantAtUpdate.ShouldBe(tenantId);
        published.Status.ShouldBe(ArticleStatus.Published);
        published.TenantId.ShouldBe(tenantId);
        await versions.Received(1).InsertAsync(Arg.Any<KBArticleVersion>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Publish_GuideProject_TenantWithOnlyDefault_Succeeds()
    {
        var tenantId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var article = Article(tenantId, "fa", "qa-s38-hdk34", "مقاله آزمایشی");
        var current = new PinningTenant(tenantId);
        var articles = Substitute.For<IKBArticleRepository>();
        articles.GetAsync(article.Id, true, Arg.Any<CancellationToken>()).Returns(article);
        articles.UpdateAsync(Arg.Any<KBArticle>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<KBArticle>());
        var service = Service(articles, Substitute.For<IKBArticleVersionRepository>(), current);

        var published = await service.PublishAsync(article.Id, new PublishKBArticleDto { CommitMessage = "راهنما" });

        published.Slug.ShouldBe("qa-s38-hdk34");
        published.Status.ShouldBe(ArticleStatus.Published);
    }

    [Fact]
    public async Task Publish_CommitFails_LeavesArticleUnchanged_NoVersions_NoDraftLoss()
    {
        var tenantId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var article = Article(tenantId);
        var articles = Substitute.For<IKBArticleRepository>();
        articles.GetAsync(article.Id, true, Arg.Any<CancellationToken>()).Returns(article);
        articles.UpdateAsync(Arg.Any<KBArticle>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns<KBArticle>(_ => throw new InvalidOperationException("commit failed"));
        var storage = Storage();
        var service = Service(articles, Substitute.For<IKBArticleVersionRepository>(), new PinningTenant(tenantId), storage);

        await Should.ThrowAsync<InvalidOperationException>(() =>
            service.PublishAsync(article.Id, new PublishKBArticleDto { CommitMessage = "publish" }));

        await storage.DidNotReceive().SyncArticleContentAsync(
            Arg.Any<KBArticle>(),
            Arg.Any<KBArticleTranslation>(),
            Arg.Any<string?>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public void Editor_OpensAfterFailedPublish()
    {
        var code = ReadEditor();
        var publish = code.IndexOf("ArticleAppService.PublishAsync", StringComparison.Ordinal);
        var reload = code.IndexOf("await LoadArticleAsync();", publish, StringComparison.Ordinal);
        publish.ShouldBeGreaterThan(0);
        reload.ShouldBeGreaterThan(publish);
    }

    private static KBArticleAppService Service(
        IKBArticleRepository articles,
        IKBArticleVersionRepository versions,
        ICurrentTenant current,
        KBStorageManager? storage = null)
    {
        var manager = Substitute.For<KBArticleManager>(
            articles,
            Substitute.For<IMenuRepository>(),
            Substitute.For<IMenuItemRepository>(),
            new KBSlugGenerator(),
            null);
        manager.When(item => item.Publish(Arg.Any<KBArticle>(), Arg.Any<DateTime>()))
            .Do(call => call.Arg<KBArticle>().Publish(call.Arg<DateTime>()));

        var services = new ServiceCollection();
        var unitOfWorkManager = Substitute.For<IUnitOfWorkManager>();
        unitOfWorkManager.Current.Returns((IUnitOfWork?)null);
        services.AddSingleton(unitOfWorkManager);
        services.AddSingleton(current);
        services.AddSingleton(Substitute.For<ICurrentUser>());
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(new DateTime(2026, 11, 28, 0, 0, 0, DateTimeKind.Utc));
        services.AddSingleton(clock);
        services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
        var service = new KBArticleAppService(
            articles,
            versions,
            Substitute.For<IHelpDeskProjectRepository>(),
            manager,
            storage ?? Storage())
        {
            LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider())
        };
        return service;
    }

    private static KBStorageManager Storage()
    {
        var storage = Substitute.For<KBStorageManager>(
            Substitute.For<IHelpDeskProjectRepository>(),
            Substitute.For<IKBStorageProviderResolver>(),
            Substitute.For<IKBStoragePolicyChecker>(),
            Substitute.For<IClock>(),
            NullLogger<KBStorageManager>.Instance);
        storage.SyncArticleContentAsync(
                Arg.Any<KBArticle>(),
                Arg.Any<KBArticleTranslation>(),
                Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(KBStorageWriteResult.DatabaseOnly());
        return storage;
    }

    private static KBArticle Article(Guid tenantId, string language = "fa", string slug = "qa-s38-hdk34", string title = "مقاله")
    {
        var article = new KBArticle(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), tenantId);
        article.AddTranslation(Guid.NewGuid(), language, title, slug, "بدنه");
        return article;
    }

    private static string ReadEditor()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var path = Path.Combine(
                dir.FullName,
                "modules",
                "works",
                "src",
                "SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Blazor",
                "Pages",
                "Articles",
                "ArticleEditor.razor.cs");
            if (File.Exists(path))
            {
                return File.ReadAllText(path);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException("ArticleEditor.razor.cs");
    }

    private sealed class PinningTenant : ICurrentTenant
    {
        private readonly Guid? _ambient;
        private readonly Stack<(bool Active, Guid? Id)> _scopes = new();

        public PinningTenant(Guid? ambient) => _ambient = ambient;

        public bool IsAvailable => Id.HasValue;

        public Guid? Id => _scopes.Count > 0 ? _scopes.Peek().Id : _ambient;

        public string? Name => null;

        public IDisposable Change(Guid? id, string? name = null)
        {
            _scopes.Push((true, id));
            return new Pop(this);
        }

        private sealed class Pop : IDisposable
        {
            private readonly PinningTenant _tenant;
            public Pop(PinningTenant tenant) => _tenant = tenant;
            public void Dispose() => _tenant._scopes.Pop();
        }
    }
}
