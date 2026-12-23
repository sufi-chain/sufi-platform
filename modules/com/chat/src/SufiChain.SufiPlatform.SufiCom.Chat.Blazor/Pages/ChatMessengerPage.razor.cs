using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Pages;

public partial class ChatMessengerPage : ChatMessengerHostBase
{
    protected bool IsAddGroupMembersDialogOpen { get; set; }

    protected bool IsMobileWorkspacePage =>
        new Uri(NavigationManager.Uri).AbsolutePath.EndsWith("/mobile", StringComparison.OrdinalIgnoreCase);

    protected bool CanManageGroupMembers =>
        MessengerState.SelectedSession?.ConversationKind == ConversationKind.Group &&
        MessengerState.SelectedSession.CreatorId == CurrentUser.Id;

    protected override async Task LoadSessionsAsync()
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            MessengerState.IsLoadingSessions = true;
            MessengerState.NotifyStateChanged();

            try
            {
                var result = await SessionAppService.GetMySessionsAsync(new GetMyChatSessionsInput
                {
                    MaxResultCount = 100,
                    SkipCount = 0,
                    Origin = ChatSessionOrigin.Default,
                    AccessMode = AccessMode.PublicAuthenticated
                });

                MessengerState.Sessions = result.Items.ToList();
            }
            finally
            {
                MessengerState.IsLoadingSessions = false;
                MessengerState.NotifyStateChanged();
            }
        }, LoadingKeys.LoadSessions);
    }

    protected Task OpenAddGroupMembersDialogAsync()
    {
        IsAddGroupMembersDialogOpen = true;
        return Task.CompletedTask;
    }

    protected async Task OnGroupMembersAddedAsync()
    {
        if (!MessengerState.SelectedSessionId.HasValue)
        {
            return;
        }

        await OnSessionSelectedAsync(MessengerState.SelectedSessionId.Value);
        await LoadSessionsAsync();
    }

    protected IReadOnlyCollection<Guid> GetExistingGroupMemberUserIds() =>
        (IReadOnlyCollection<Guid>?)MessengerState.SelectedSession?.Participants
            .Where(participant => participant.UserId.HasValue && participant.LeftAt == null)
            .Select(participant => participant.UserId!.Value)
            .ToList()
        ?? Array.Empty<Guid>();
}
