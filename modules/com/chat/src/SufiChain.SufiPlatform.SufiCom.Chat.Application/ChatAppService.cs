using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiCom.Chat.Localization;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.Application.Services;
using Volo.Abp.Authorization;

namespace SufiChain.SufiPlatform.SufiCom.Chat;

public abstract class ChatAppService : SufiApplicationService
{
    protected ChatAppService()
    {
        LocalizationResource = typeof(ChatResource);
    }

    protected IChatParticipantRepository ChatParticipantRepository =>
        LazyServiceProvider.LazyGetRequiredService<IChatParticipantRepository>();

    /// <summary>
    /// Matches <c>ChatSessionAppService.GetAsync</c>: operators and session readers
    /// may open any tenant session; inbox users must be the creator or a participant.
    /// </summary>
    protected virtual async Task EnsureCanAccessSessionAsync(ChatSession session)
    {
        if (await CanAccessSessionAsync(session))
        {
            return;
        }

        throw new AbpAuthorizationException();
    }

    protected virtual async Task<bool> CanAccessSessionAsync(ChatSession session)
    {
        if (await IsGrantedAnyAsync(
                ChatPermissions.Sessions.Default,
                ChatPermissions.Inbox.Operator,
                ChatPermissions.Inbox.Admin,
                ChatPermissions.Inbox.Reply))
        {
            return true;
        }

        return CurrentUser.Id.HasValue &&
            (session.CreatorId == CurrentUser.Id ||
             await ChatParticipantRepository.IsParticipantAsync(session.Id, CurrentUser.Id));
    }

    protected virtual async Task EnsureCanReadMessagesAsync()
    {
        if (await IsGrantedAnyAsync(
            ChatPermissions.Messages.Default,
            ChatPermissions.Inbox.User,
            ChatPermissions.Inbox.Operator,
            ChatPermissions.Inbox.Reply))
        {
            return;
        }

        await CheckPolicyAsync(ChatPermissions.Messages.Default);
    }

    protected virtual async Task EnsureCanSendMessagesAsync()
    {
        if (await IsGrantedAnyAsync(
            ChatPermissions.Messages.Send,
            ChatPermissions.Inbox.User,
            ChatPermissions.Inbox.Reply))
        {
            return;
        }

        await CheckPolicyAsync(ChatPermissions.Messages.Send);
    }

    protected virtual async Task<bool> IsGrantedAnyAsync(params string[] permissionNames)
    {
        foreach (var permissionName in permissionNames)
        {
            if (await AuthorizationService.IsGrantedAsync(permissionName))
            {
                return true;
            }
        }

        return false;
    }
}
