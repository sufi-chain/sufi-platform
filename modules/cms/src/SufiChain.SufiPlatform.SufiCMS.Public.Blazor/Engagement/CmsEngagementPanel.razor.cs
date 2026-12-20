using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.UI.Blazor.Components;
using SufiChain.SufiPlatform.SufiCMS.Engagement;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Engagement;

public partial class CmsEngagementPanel : PublicCMSComponentBase
{
    [Parameter] public Guid PageId { get; set; }

    [Inject] protected IPublicEngagementAppService EngagementAppService { get; set; } = default!;

    protected EngagementSummaryDto? Summary { get; set; }
    protected new bool IsLoading { get; set; } = true;
    protected bool IsSubmitting { get; set; }
    protected int SelectedRating { get; set; }
    protected string AuthorName { get; set; } = string.Empty;
    protected string CommentBody { get; set; } = string.Empty;
    protected string? CommentPendingNotice { get; set; }

    private IReadOnlyList<ChatTimelineMessage> ConversationMessages =>
        Summary?.Comments
            .OrderBy(c => c.CreationTime)
            .Select(ToTimelineMessage)
            .ToList()
        ?? (IReadOnlyList<ChatTimelineMessage>)Array.Empty<ChatTimelineMessage>();

    protected override async Task OnParametersSetAsync()
    {
        IsLoading = true;
        Summary = await EngagementAppService.GetSummaryAsync(PageId);
        IsLoading = false;
    }

    protected virtual long GetReactionCount(string kind) =>
        Summary?.Reactions.FirstOrDefault(x => x.Kind == kind)?.Count ?? 0;

    protected virtual async Task ReactAsync(string kind)
    {
        IsSubmitting = true;
        try
        {
            var reaction = await EngagementAppService.ReactAsync(new ReactToContentDto { PageId = PageId, Kind = kind });
            ApplyReaction(reaction);
            Summary = await EngagementAppService.GetSummaryAsync(PageId);
            ApplyReaction(reaction);
        }
        finally
        {
            IsSubmitting = false;
        }
    }

    protected virtual async Task RateAsync(int value)
    {
        IsSubmitting = true;
        try
        {
            SelectedRating = value;
            var rating = await EngagementAppService.RateAsync(new RateContentDto { PageId = PageId, Value = value });
            ApplyRating(rating);
            Summary = await EngagementAppService.GetSummaryAsync(PageId);
            ApplyRating(rating);
        }
        finally
        {
            IsSubmitting = false;
        }
    }

    private void ApplyReaction(ReactionSummaryDto reaction)
    {
        if (Summary == null)
        {
            return;
        }

        var existing = Summary.Reactions.FirstOrDefault(x => x.Kind == reaction.Kind);
        if (existing == null)
        {
            Summary.Reactions.Add(reaction);
            return;
        }

        existing.Count = Math.Max(existing.Count, reaction.Count);
    }

    private void ApplyRating(RatingSummaryDto rating)
    {
        if (Summary == null)
        {
            return;
        }

        if (Summary.Rating.Count < rating.Count)
        {
            Summary.Rating = rating;
        }
    }

    private async Task OnComposerSendAsync(ChatComposerSendRequest request)
    {
        CommentBody = request.Body ?? string.Empty;
        await AddCommentAsync();
    }

    private ChatTimelineMessage ToTimelineMessage(PublicCommentDto comment)
    {
        return new ChatTimelineMessage
        {
            Id = comment.Id,
            Body = comment.Body,
            CreationTime = comment.CreationTime,
            SenderKind = ChatMessageSenderKind.Visitor,
            SenderDisplayName = comment.AuthorName ?? L["Engagement.Anonymous"].Value,
            Payload = comment
        };
    }

    protected virtual async Task AddCommentAsync()
    {
        if (string.IsNullOrWhiteSpace(CommentBody))
        {
            return;
        }

        IsSubmitting = true;
        try
        {
            await EngagementAppService.AddCommentAsync(new CreateCommentDto
            {
                PageId = PageId,
                AuthorName = string.IsNullOrWhiteSpace(AuthorName) ? null : AuthorName,
                Body = CommentBody
            });

            CommentBody = string.Empty;
            CommentPendingNotice = L["Engagement.CommentPendingApproval"];
            Summary = await EngagementAppService.GetSummaryAsync(PageId);
        }
        finally
        {
            IsSubmitting = false;
        }
    }

    protected virtual Task OnCommentTypingAsync(string text)
    {
        if (!string.IsNullOrEmpty(text))
        {
            CommentPendingNotice = null;
        }

        return Task.CompletedTask;
    }

    protected virtual void ClearPendingNotice() => CommentPendingNotice = null;
}
