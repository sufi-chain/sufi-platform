using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiCom.Chat.Localization;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiCom.Chat;

public abstract class ChatAppService : SufiApplicationService
{
    protected ChatAppService()
    {
        LocalizationResource = typeof(ChatResource);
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
