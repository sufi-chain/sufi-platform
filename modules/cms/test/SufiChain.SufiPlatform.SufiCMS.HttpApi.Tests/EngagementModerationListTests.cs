using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.SufiCMS.Caching;
using SufiChain.SufiPlatform.SufiCMS.Engagement;
using SufiChain.SufiPlatform.SufiCMS.Permissions;
using Volo.Abp.Authorization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

/// <summary>CMS-09. Approved comments stay listed, and delete removes them from the public page.</summary>
public class EngagementModerationListTests
{
    private readonly List<Comment> _comments = [];
    private readonly CommentThread _thread;
    private readonly Guid _pageId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private readonly Guid _approvedId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    public EngagementModerationListTests()
    {
        _thread = new CommentThread(Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"), CMSConsts.TagLinkEntityType, _pageId);
        _comments.Add(new Comment(Guid.Parse("11111111-1111-1111-1111-111111111111"), _thread.Id, "pending body"));
        var approved = new Comment(_approvedId, _thread.Id, "approved body");
        approved.SetStatus(CommentStatus.Approved);
        _comments.Add(approved);
    }

    [Fact]
    public async Task GetComments_FilterApproved_ReturnsApprovedOnly()
    {
        var (moderation, _) = Services(granted: true);

        var page = await moderation.GetCommentsAsync(new GetCommentsInput
        {
            Status = CommentStatus.Approved,
            MaxResultCount = 20
        });

        page.Items.ShouldAllBe(item => item.Status == CommentStatus.Approved);
        page.Items.ShouldContain(item => item.Body == "approved body");
        page.Items.ShouldNotContain(item => item.Body == "pending body");
    }

    [Fact]
    public async Task DeleteComment_RemovesFromPublicSummary()
    {
        var (moderation, publicApi) = Services(granted: true);
        var before = await publicApi.GetSummaryAsync(_pageId);
        before.Comments.ShouldContain(comment => comment.Body == "approved body");

        await moderation.DeleteCommentAsync(_approvedId);

        var after = await publicApi.GetSummaryAsync(_pageId);
        after.Comments.ShouldNotContain(comment => comment.Body == "approved body");
        after.Comments.ShouldNotContain(comment => comment.Body == "pending body");
    }

    [Fact]
    public async Task DeleteComment_WithoutPermission_Forbidden()
    {
        var (moderation, publicApi) = Services(granted: false);

        await Should.ThrowAsync<AbpAuthorizationException>(() => moderation.DeleteCommentAsync(_approvedId));

        var summary = await publicApi.GetSummaryAsync(_pageId);
        summary.Comments.ShouldContain(comment => comment.Body == "approved body");
    }

    private (EngagementModerationAppService Moderation, PublicEngagementAppService Public) Services(bool granted)
    {
        var comments = Substitute.For<ICommentRepository>();
        comments.GetModerationPageAsync(
                Arg.Any<Guid?>(),
                Arg.Any<CommentStatus?>(),
                Arg.Any<Guid?>(),
                Arg.Any<int>(),
                Arg.Any<int>(),
                Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var status = call.ArgAt<CommentStatus?>(1);
                var threadId = call.ArgAt<Guid?>(2);
                var items = _comments
                    .Where(comment => (status == null || comment.Status == status) && (threadId == null || comment.CommentThreadId == threadId))
                    .ToList();
                return (items, (long)items.Count);
            });
        comments.GetListByThreadAsync(Arg.Any<Guid>(), Arg.Any<CommentStatus?>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var threadId = call.ArgAt<Guid>(0);
                var status = call.ArgAt<CommentStatus?>(1);
                return _comments
                    .Where(comment => comment.CommentThreadId == threadId && (status == null || comment.Status == status))
                    .ToList();
            });
        comments.GetAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => _comments.Single(comment => comment.Id == call.ArgAt<Guid>(0)));
        comments.DeleteAsync(Arg.Any<Comment>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var comment = call.Arg<Comment>();
                _comments.RemoveAll(item => item.Id == comment.Id);
                return Task.CompletedTask;
            });

        var threads = Substitute.For<ICommentThreadRepository>();
        threads.GetAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(_thread);
        threads.FindByTargetAsync(Arg.Any<string>(), Arg.Any<Guid>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>())
            .Returns(_thread);

        var features = Substitute.For<IFeatureChecker>();
        features.IsEnabledAsync(Arg.Any<string>()).Returns(true);
        var permissions = Substitute.For<IPermissionChecker>();
        permissions.IsGrantedAsync(CMSPermissions.Engagement.Moderate).Returns(granted);
        permissions.IsGrantedAsync(Arg.Is<string>(name => name != CMSPermissions.Engagement.Moderate)).Returns(false);
        var bus = Substitute.For<IDistributedEventBus>();
        var moderation = new EngagementModerationAppService(threads, comments, bus, features, permissions);
        var cache = Substitute.For<IDistributedCache<CMSEngagementCacheItem>>();
        cache.GetAsync(Arg.Any<string>(), Arg.Any<bool?>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns((CMSEngagementCacheItem?)null);
        cache.SetAsync(
                Arg.Any<string>(),
                Arg.Any<CMSEngagementCacheItem>(),
                Arg.Any<DistributedCacheEntryOptions?>(),
                Arg.Any<bool?>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        var stamps = Substitute.For<ICMSCacheStampService>();
        stamps.GetStampAsync(Arg.Any<Guid?>(), Arg.Any<string>()).Returns("stamp");
        var reactions = Substitute.For<IReactionRepository>();
        reactions.GetListByPageAsync(Arg.Any<Guid>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>())
            .Returns([]);
        var ratings = Substitute.For<IRatingRepository>();
        ratings.GetListByPageAsync(Arg.Any<Guid>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>())
            .Returns([]);
        var publicApi = new PublicEngagementAppService(
            threads, comments, reactions, ratings, bus, features, cache, stamps);

        var tenant = Substitute.For<ICurrentTenant>();
        tenant.Id.Returns((Guid?)null);
        var services = new ServiceCollection();
        services.AddSingleton(tenant);
        services.AddSingleton(features);
        var provider = services.BuildServiceProvider();
        var lazy = new AbpLazyServiceProvider(provider);
        moderation.LazyServiceProvider = lazy;
        publicApi.LazyServiceProvider = lazy;
        return (moderation, publicApi);
    }
}
