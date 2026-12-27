using Microsoft.Extensions.Caching.Distributed;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Feedback;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;

public class KBArticleFeedbackLedgerTests
{
    [Fact]
    public async Task The_same_visitor_or_user_cannot_vote_twice()
    {
        var cache = new DictionaryCache();
        var project = PublicProject();
        var article = Published(project.Id);
        var visitor = Service(cache, userId: null, project, article);
        var articleId = article.Id;
        var projectId = project.Id;

        var first = await visitor.CreateAsync(Input(projectId, articleId, helpful: true, visitorId: "visitor-a"));
        var second = await visitor.CreateAsync(Input(projectId, articleId, helpful: false, visitorId: "visitor-a"));
        var other = await visitor.CreateAsync(Input(projectId, articleId, helpful: false, visitorId: "visitor-b"));

        first.AlreadyRecorded.ShouldBeFalse();
        second.AlreadyRecorded.ShouldBeTrue();
        second.Id.ShouldBe(first.Id);
        second.Helpful.ShouldBeTrue();
        other.AlreadyRecorded.ShouldBeFalse();
        other.Id.ShouldNotBe(first.Id);

        var userId = Guid.NewGuid();
        var user = Service(cache, userId, project, article);
        var userFirst = await user.CreateAsync(Input(projectId, articleId, helpful: true, visitorId: "visitor-c"));
        var userSecond = await user.CreateAsync(Input(projectId, articleId, helpful: false, visitorId: "visitor-d"));
        userSecond.AlreadyRecorded.ShouldBeTrue();
        userSecond.Id.ShouldBe(userFirst.Id);
        userSecond.Helpful.ShouldBeTrue();
    }

    [Fact]
    public async Task Feedback_is_refused_when_the_article_is_not_public()
    {
        var cache = new DictionaryCache();
        var project = PublicProject();
        var article = Published(project.Id);
        article.SetVisibility(ArticleVisibility.Internal);
        var visitor = Service(cache, userId: null, project, article);

        await Should.ThrowAsync<EntityNotFoundException>(() =>
            visitor.CreateAsync(Input(project.Id, article.Id, helpful: true, visitorId: "visitor-a")));
    }

    private static KBArticleFeedbackAppService Service(
        IDistributedCache cache,
        Guid? userId,
        HelpDeskProject project,
        KBArticle article)
    {
        var articles = Substitute.For<IKBArticleRepository>();
        articles.FindAsync(article.Id, includeDetails: true).Returns(article);
        var projects = Substitute.For<IHelpDeskProjectRepository>();
        projects.FindAsync(project.Id).Returns(project);
        var service = new KBArticleFeedbackAppService(cache, new SequenceGuidGenerator(), articles, projects);
        var user = Substitute.For<ICurrentUser>();
        user.Id.Returns(userId);
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(new DateTime(2026, 11, 19, 0, 0, 0, DateTimeKind.Utc));
        var tenant = Substitute.For<ICurrentTenant>();
        tenant.Id.Returns((Guid?)null);
        var lazy = Substitute.For<IAbpLazyServiceProvider>();
        lazy.LazyGetRequiredService<ICurrentUser>().Returns(user);
        lazy.LazyGetRequiredService<IClock>().Returns(clock);
        lazy.LazyGetRequiredService<ICurrentTenant>().Returns(tenant);
        service.LazyServiceProvider = lazy;
        return service;
    }

    private sealed class SequenceGuidGenerator : IGuidGenerator
    {
        private int _n;

        public Guid Create() => Guid.Parse($"00000000-0000-0000-0000-{++_n:D12}");
    }

    private sealed class DictionaryCache : IDistributedCache
    {
        private readonly Dictionary<string, byte[]> _values = new(StringComparer.Ordinal);

        public byte[]? Get(string key) => _values.TryGetValue(key, out var value) ? value : null;

        public Task<byte[]?> GetAsync(string key, CancellationToken token = default) => Task.FromResult(Get(key));

        public void Refresh(string key)
        {
        }

        public Task RefreshAsync(string key, CancellationToken token = default) => Task.CompletedTask;

        public void Remove(string key) => _values.Remove(key);

        public Task RemoveAsync(string key, CancellationToken token = default)
        {
            Remove(key);
            return Task.CompletedTask;
        }

        public void Set(string key, byte[] value, DistributedCacheEntryOptions options) => _values[key] = value;

        public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
        {
            Set(key, value, options);
            return Task.CompletedTask;
        }
    }

    private static CreateKBArticleFeedbackDto Input(Guid projectId, Guid articleId, bool helpful, string visitorId)
    {
        return new CreateKBArticleFeedbackDto
        {
            ProjectId = projectId,
            ArticleId = articleId,
            LanguageCode = "en",
            Helpful = helpful,
            VisitorId = visitorId
        };
    }

    private static HelpDeskProject PublicProject()
    {
        var project = new HelpDeskProject(Guid.NewGuid(), "Support", "support");
        project.SetIsKnowledgeBasePublic(true);
        return project;
    }

    private static KBArticle Published(Guid projectId)
    {
        var article = new KBArticle(Guid.NewGuid(), projectId, Guid.NewGuid());
        article.AddTranslation(Guid.NewGuid(), "en", "Public article", "public-article", "body");
        article.Publish(DateTime.UtcNow);
        return article;
    }
}
