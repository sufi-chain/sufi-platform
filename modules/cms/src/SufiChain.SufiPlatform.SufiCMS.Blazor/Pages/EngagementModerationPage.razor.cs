using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;
using SufiChain.SufiPlatform.SufiCMS.Engagement;
using SufiChain.SufiPlatform.SufiCMS.Features;
using Volo.Abp.Features;
using SufiChain.SufiPlatform.SufiCMS.PendingActions;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Pages;

public partial class EngagementModerationPage : CMSComponentBase
{
    [Inject] protected IEngagementModerationAppService ModerationAppService { get; set; } = default!;
    [Inject] protected IFeatureChecker FeatureChecker { get; set; } = default!;

    private bool _engagementEnabled;

    protected List<CommentDto> Comments { get; set; } = [];

    protected string StatusFilter { get; set; } = "Pending";

    private bool _assistantOpen;
    private CmsAssistantWidget? _assistant;

    private IReadOnlyList<ChatTimelineMessage> ConversationMessages =>
        Comments
            .OrderByDescending(c => c.CreationTime)
            .Select(comment => new ChatTimelineMessage
            {
                Id = comment.Id,
                Body = comment.Body,
                CreationTime = comment.CreationTime,
                SenderKind = ChatMessageSenderKind.Visitor,
                SenderUserId = comment.AuthorUserId,
                CreatorId = comment.CreatorId,
                SenderDisplayName = comment.AuthorName ?? L["Engagement.Anonymous"].Value,
                Payload = comment
            })
            .ToList();

    protected override async Task OnInitializedAsync()
    {
        _engagementEnabled = await FeatureChecker.IsEnabledAsync(CMSFeatures.Enable)
            && await FeatureChecker.IsEnabledAsync(CMSFeatures.EnableEngagement);
        if (_engagementEnabled)
        {
            await LoadAsync();
        }
    }

    protected virtual async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            var page = await ModerationAppService.GetCommentsAsync(new GetCommentsInput
            {
                Status = StatusOf(StatusFilter),
                MaxResultCount = 100
            });
            Comments = page.Items.ToList();
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            IsLoading = false;
        }
    }

    protected Task AskDraftReplyAsync(CommentDto comment) =>
        _assistant?.AskAsync(string.Format(L["CmsEngagement:DraftReplyPrompt"], comment.Id, comment.Body)) ?? Task.CompletedTask;

    protected IDictionary<string, string> BuildAssistantContext() => new Dictionary<string, string>
    {
        ["pendingComments"] = Comments.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)
    };

    protected Task OnAssistantActionResolvedAsync(CmsPendingActionDto action) => LoadAsync();

    protected Task OnStatusChangedAsync(string value)
    {
        StatusFilter = value;
        return LoadAsync();
    }

    protected virtual async Task DeleteAsync(CommentDto comment)
    {
        var author = string.IsNullOrWhiteSpace(comment.AuthorName) ? L["Engagement.Anonymous"].Value : comment.AuthorName;
        if (!await Message.ConfirmAsync(string.Format(L["Engagement.DeleteConfirm"], author)))
        {
            return;
        }

        try
        {
            await ModerationAppService.DeleteCommentAsync(comment.Id);
            await Message.SuccessAsync(L["SavedSuccessfully"]);
            await LoadAsync();
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
    }

    protected static CommentStatus? StatusOf(string value) => value switch
    {
        "Approved" => CommentStatus.Approved,
        "Rejected" => CommentStatus.Rejected,
        "All" => null,
        _ => CommentStatus.Pending
    };

    protected virtual async Task ModerateAsync(Guid id, CommentStatus status)
    {
        try
        {
            await ModerationAppService.ModerateCommentAsync(id, new ModerateCommentDto { Status = status });
            await Message.SuccessAsync(L["SavedSuccessfully"]);
            await LoadAsync();
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
    }
}
