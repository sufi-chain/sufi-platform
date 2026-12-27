using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Permissions;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Presence;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Repositories;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Services;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Presence;

public class LiveChatPresenceAppService : SufiApplicationService, ILiveChatPresenceAppService
{
    private readonly LiveChatPresenceService _presenceService;
    private readonly IOperatorPresenceRepository _presenceRepository;

    public LiveChatPresenceAppService(
        LiveChatPresenceService presenceService,
        IOperatorPresenceRepository presenceRepository)
    {
        _presenceService = presenceService;
        _presenceRepository = presenceRepository;
    }

    [Authorize(LiveChatPermissions.ManagePresence)]
    public virtual async Task<OperatorPresenceDto> SetStatusAsync(SetPresenceInput input)
    {
        var presence = await _presenceService.SetStatusAsync(CurrentUser.Id ?? Guid.Empty, input.Status);
        return MapToDto(presence);
    }

    [Authorize(LiveChatPermissions.ManagePresence)]
    public virtual async Task<OperatorPresenceDto> HeartbeatAsync()
    {
        var presence = await _presenceService.HeartbeatAsync(CurrentUser.Id ?? Guid.Empty);
        return MapToDto(presence);
    }

    /// <summary>Read-only current status. Does not mutate or refresh the heartbeat.</summary>
    [Authorize(LiveChatPermissions.ManagePresence)]
    public virtual async Task<OperatorPresenceDto> GetMyStatusAsync()
    {
        var operatorId = CurrentUser.Id ?? Guid.Empty;
        var presence = await _presenceRepository.FindByOperatorAsync(operatorId, CurrentTenant.Id);

        if (presence is null)
        {
            return new OperatorPresenceDto
            {
                OperatorUserId = operatorId,
                Status = LiveChatOperatorPresenceStatus.Offline,
                EffectiveStatus = LiveChatOperatorPresenceStatus.Offline
            };
        }

        return MapToDto(presence);
    }

    protected virtual OperatorPresenceDto MapToDto(OperatorPresence presence)
    {
        var now = Clock.Now;
        return new OperatorPresenceDto
        {
            Id = presence.Id,
            TenantId = presence.TenantId,
            OperatorUserId = presence.OperatorUserId,
            Status = presence.Status,
            EffectiveStatus = presence.EffectiveStatus(now),
            LastHeartbeatAt = presence.LastHeartbeatAt
        };
    }
}
