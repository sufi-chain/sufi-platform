using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Caching.Distributed;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.SufiCMS.Caching;
using SufiChain.SufiPlatform.SufiCMS.Features;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using SufiChain.SufiPlatform.SufiCMS.Permissions;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Authorization.Permissions;
using SufiChain.SufiPlatform.Application.Services;
using Volo.Abp.Caching;
using Volo.Abp.EventBus.Distributed;
using System.Threading.Tasks;

namespace SufiChain.SufiPlatform.SufiCMS.Engagement;

[AllowAnonymous]
public class PublicEngagementAppService : SufiApplicationService, IPublicEngagementAppService
{
    protected ICommentThreadRepository ThreadRepository { get; }
    protected ICommentRepository CommentRepository { get; }
    protected IReactionRepository ReactionRepository { get; }
    protected IRatingRepository RatingRepository { get; }
    protected IDistributedEventBus DistributedEventBus { get; }
    new IFeatureChecker FeatureChecker { get; }
    protected IDistributedCache<CMSEngagementCacheItem> Cache { get; }
    protected ICMSCacheStampService StampService { get; }

    public PublicEngagementAppService(
        ICommentThreadRepository threadRepository,
        ICommentRepository commentRepository,
        IReactionRepository reactionRepository,
        IRatingRepository ratingRepository,
        IDistributedEventBus distributedEventBus,
        IFeatureChecker featureChecker,
        IDistributedCache<CMSEngagementCacheItem> cache,
        ICMSCacheStampService stampService)
    {
        ThreadRepository = threadRepository;
        CommentRepository = commentRepository;
        ReactionRepository = reactionRepository;
        RatingRepository = ratingRepository;
        DistributedEventBus = distributedEventBus;
        FeatureChecker = featureChecker;
        Cache = cache;
        StampService = stampService;
        LocalizationResource = typeof(SufiCMSResource);
        ObjectMapperContext = typeof(SufiCMSApplicationModule);
    }

    public virtual async Task<EngagementSummaryDto> GetSummaryAsync(Guid pageId)
    {
        if (!await IsEngagementEnabledAsync())
        {
            return new EngagementSummaryDto { IsEnabled = false, PageId = pageId };
        }

        var bucket = CMSCacheBuckets.Engagement(pageId);
        var stamp = await StampService.GetStampAsync(CurrentTenant.Id, bucket);
        var key = $"{CurrentTenant.Id?.ToString("N") ?? "host"}:{bucket}";
        var cached = await Cache.GetAsync(key);
        if (cached?.Stamp == stamp)
        {
            return cached.Summary;
        }

        var thread = await ThreadRepository.FindByTargetAsync(CMSConsts.TagLinkEntityType, pageId, CurrentTenant.Id);
        var comments = thread == null
            ? new List<Comment>()
            : await CommentRepository.GetListByThreadAsync(thread.Id, CommentStatus.Approved);
        var reactions = await ReactionRepository.GetListByPageAsync(pageId, CurrentTenant.Id);
        var ratings = await RatingRepository.GetListByPageAsync(pageId, CurrentTenant.Id);

        var summary = new EngagementSummaryDto
        {
            IsEnabled = true,
            PageId = pageId,
            Comments = comments.Select(MapPublicComment).ToList(),
            Reactions = reactions.Select(x => new ReactionSummaryDto { Kind = x.Kind, Count = x.Count }).ToList(),
            Rating = CreateRatingSummary(ratings)
        };

        await Cache.SetAsync(key, new CMSEngagementCacheItem { Stamp = stamp, Summary = summary }, CreateCacheOptions());
        return summary;
    }

    public virtual async Task<PublicCommentDto> AddCommentAsync(CreateCommentDto input)
    {
        await EnsureEngagementEnabledAsync();

        var thread = await ThreadRepository.FindByTargetAsync(CMSConsts.TagLinkEntityType, input.PageId, CurrentTenant.Id);
        if (thread == null)
        {
            thread = new CommentThread(GuidGenerator.Create(), CMSConsts.TagLinkEntityType, input.PageId, CurrentTenant.Id);
            await ThreadRepository.InsertAsync(thread, autoSave: true);
        }

        if (thread.Status != CommentThreadStatus.Open)
        {
            throw new BusinessException(CMSErrorCodes.CommentThreadClosed);
        }

        var comment = new Comment(
            GuidGenerator.Create(),
            thread.Id,
            input.Body,
            CurrentTenant.Id,
            CurrentUser.Id,
            CurrentUser.Name ?? input.AuthorName);

        await CommentRepository.InsertAsync(comment, autoSave: true);
        await BumpEngagementAsync(input.PageId);
        return MapPublicComment(comment);
    }

    public virtual async Task<ReactionSummaryDto> ReactAsync(ReactToContentDto input)
    {
        await EnsureEngagementEnabledAsync();

        var reaction = await ReactionRepository.FindByKindAsync(input.PageId, input.Kind, CurrentTenant.Id);
        if (reaction == null)
        {
            reaction = new Reaction(GuidGenerator.Create(), input.PageId, input.Kind, CurrentTenant.Id);
            await ReactionRepository.InsertAsync(reaction, autoSave: true);
        }

        reaction.Increment();
        await ReactionRepository.UpdateAsync(reaction, autoSave: true);
        await BumpEngagementAsync(input.PageId);

        return new ReactionSummaryDto { Kind = reaction.Kind, Count = reaction.Count };
    }

    public virtual async Task<RatingSummaryDto> RateAsync(RateContentDto input)
    {
        await EnsureEngagementEnabledAsync();

        var sessionKey = CurrentUser.Id.HasValue
            ? null
            : string.IsNullOrWhiteSpace(input.SessionKey) ? GuidGenerator.Create().ToString("N") : input.SessionKey;
        var rating = await RatingRepository.FindByUserAsync(input.PageId, CurrentUser.Id, sessionKey, CurrentTenant.Id);
        if (rating == null)
        {
            rating = new Rating(GuidGenerator.Create(), input.PageId, input.Value, CurrentTenant.Id, CurrentUser.Id, sessionKey);
            await RatingRepository.InsertAsync(rating, autoSave: true);
        }
        else
        {
            rating.SetValue(input.Value);
            await RatingRepository.UpdateAsync(rating, autoSave: true);
        }

        await BumpEngagementAsync(input.PageId);
        return CreateRatingSummary(await RatingRepository.GetListByPageAsync(input.PageId, CurrentTenant.Id));
    }

    protected virtual async Task EnsureEngagementEnabledAsync()
    {
        if (!await IsEngagementEnabledAsync())
        {
            throw new BusinessException(CMSErrorCodes.EngagementDisabled);
        }
    }

    protected virtual Task<bool> IsEngagementEnabledAsync()
    {
        return FeatureChecker.IsEnabledAsync(CMSFeatures.EnableEngagement);
    }

    protected virtual async Task BumpEngagementAsync(Guid pageId)
    {
        var occurredAt = Clock.Now;
        var eventId = GuidGenerator.Create();

        // React/rate refresh the summary on the same request. Event-driven stamp
        // bumps can land after that read, so invalidate the engagement cache now.
        await StampService.BumpAsync(CurrentTenant.Id, CMSCacheBuckets.Engagement(pageId));
        await Cache.RemoveAsync($"{CurrentTenant.Id?.ToString("N") ?? "host"}:{CMSCacheBuckets.Engagement(pageId)}");

        await DistributedEventBus.PublishAsync(new SufiCMSContentChangedEto
        {
            Id = eventId,
            TenantId = CurrentTenant.Id,
            OccurredAt = occurredAt,
            PageId = pageId,
            Buckets = [CMSCacheBuckets.Engagement(pageId)]
        });

        await DistributedEventBus.PublishAsync(new CMSEngagementReceivedEto
        {
            Id = GuidGenerator.Create(),
            TenantId = CurrentTenant.Id,
            OccurredAt = occurredAt,
            PageId = pageId
        });
    }

    protected virtual PublicCommentDto MapPublicComment(Comment comment)
    {
        return new PublicCommentDto
        {
            Id = comment.Id,
            AuthorName = comment.AuthorName,
            Body = comment.Body,
            CreationTime = comment.CreationTime
        };
    }

    protected virtual RatingSummaryDto CreateRatingSummary(IReadOnlyCollection<Rating> ratings)
    {
        return new RatingSummaryDto
        {
            Count = ratings.Count,
            Average = ratings.Count == 0 ? 0 : Math.Round(ratings.Average(x => x.Value), 2)
        };
    }

    protected virtual DistributedCacheEntryOptions CreateCacheOptions() => new()
    {
        SlidingExpiration = TimeSpan.FromMinutes(15)
    };
}

[Authorize(CMSPermissions.Engagement.Moderate)]
[RequiresFeature(CMSFeatures.Enable, CMSFeatures.EnableEngagement)]
public class EngagementModerationAppService : SufiApplicationService, IEngagementModerationAppService
{
    protected ICommentThreadRepository ThreadRepository { get; }
    protected ICommentRepository CommentRepository { get; }
    protected IDistributedEventBus DistributedEventBus { get; }
    new IFeatureChecker FeatureChecker { get; }
    protected IPermissionChecker PermissionChecker { get; }

    public EngagementModerationAppService(
        ICommentThreadRepository threadRepository,
        ICommentRepository commentRepository,
        IDistributedEventBus distributedEventBus,
        IFeatureChecker featureChecker,
        IPermissionChecker permissionChecker)
    {
        ThreadRepository = threadRepository;
        CommentRepository = commentRepository;
        DistributedEventBus = distributedEventBus;
        FeatureChecker = featureChecker;
        PermissionChecker = permissionChecker;
        LocalizationResource = typeof(SufiCMSResource);
    }

    public virtual async Task<List<CommentDto>> GetPendingCommentsAsync()
    {
        await EnsureEngagementEnabledAsync();
        var comments = await CommentRepository.GetPendingListAsync(CurrentTenant.Id);
        return comments.Select(MapComment).ToList();
    }

    public virtual async Task<PagedResultDto<CommentDto>> GetCommentsAsync(GetCommentsInput input)
    {
        await EnsureCanModerateAsync();
        await EnsureEngagementEnabledAsync();
        Guid? threadId = null;
        if (input.PageId.HasValue)
        {
            var thread = await ThreadRepository.FindByTargetAsync(CMSConsts.TagLinkEntityType, input.PageId.Value, CurrentTenant.Id);
            if (thread == null)
            {
                return new PagedResultDto<CommentDto>(0, []);
            }

            threadId = thread.Id;
        }

        var page = await CommentRepository.GetModerationPageAsync(
            CurrentTenant.Id,
            input.Status,
            threadId,
            input.SkipCount,
            input.MaxResultCount);
        return new PagedResultDto<CommentDto>(page.Total, page.Items.Select(MapComment).ToList());
    }

    public virtual async Task<CommentDto> ModerateCommentAsync(Guid id, ModerateCommentDto input)
    {
        await EnsureEngagementEnabledAsync();
        var comment = await CommentRepository.GetAsync(id);
        comment.SetStatus(input.Status);
        await CommentRepository.UpdateAsync(comment, autoSave: true);
        var thread = await ThreadRepository.GetAsync(comment.CommentThreadId);
        await DistributedEventBus.PublishAsync(new SufiCMSContentChangedEto
        {
            TenantId = CurrentTenant.Id,
            PageId = thread.TargetId,
            Buckets = [CMSCacheBuckets.Engagement(thread.TargetId)]
        });

        return MapComment(comment);
    }

    public virtual async Task DeleteCommentAsync(Guid id)
    {
        await EnsureCanModerateAsync();
        await EnsureEngagementEnabledAsync();
        var comment = await CommentRepository.GetAsync(id);
        var thread = await ThreadRepository.GetAsync(comment.CommentThreadId);
        await CommentRepository.DeleteAsync(comment, autoSave: true);
        await DistributedEventBus.PublishAsync(new SufiCMSContentChangedEto
        {
            TenantId = CurrentTenant.Id,
            PageId = thread.TargetId,
            Buckets = [CMSCacheBuckets.Engagement(thread.TargetId)]
        });
    }

    protected virtual async Task EnsureCanModerateAsync()
    {
        if (!await PermissionChecker.IsGrantedAsync(CMSPermissions.Engagement.Moderate))
        {
            throw new AbpAuthorizationException(code: AbpAuthorizationErrorCodes.GivenPolicyHasNotGrantedWithPolicyName)
                .WithData("PolicyName", CMSPermissions.Engagement.Moderate);
        }
    }

    protected virtual async Task EnsureEngagementEnabledAsync()
    {
        if (!await FeatureChecker.IsEnabledAsync(CMSFeatures.EnableEngagement))
        {
            throw new BusinessException(CMSErrorCodes.EngagementDisabled);
        }
    }

    protected virtual CommentDto MapComment(Comment comment)
    {
        return new CommentDto
        {
            Id = comment.Id,
            TenantId = comment.TenantId,
            CommentThreadId = comment.CommentThreadId,
            AuthorUserId = comment.AuthorUserId,
            AuthorName = comment.AuthorName,
            Body = comment.Body,
            Status = comment.Status,
            CreationTime = comment.CreationTime,
            CreatorId = comment.CreatorId,
            LastModificationTime = comment.LastModificationTime,
            LastModifierId = comment.LastModifierId,
            IsDeleted = comment.IsDeleted,
            DeleterId = comment.DeleterId,
            DeletionTime = comment.DeletionTime
        };
    }
}
