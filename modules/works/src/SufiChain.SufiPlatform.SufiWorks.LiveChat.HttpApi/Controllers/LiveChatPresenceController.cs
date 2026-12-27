using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Permissions;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Presence;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Controllers;

[Area(LiveChatRemoteServiceConsts.ModuleName)]
[Route("api/admin/livechat/presence")]
public class LiveChatPresenceController : LiveChatController, ILiveChatPresenceAppService
{
    private readonly ILiveChatPresenceAppService _presenceAppService;

    public LiveChatPresenceController(ILiveChatPresenceAppService presenceAppService)
    {
        _presenceAppService = presenceAppService;
    }

    [HttpPost("status")]
    [Authorize(LiveChatPermissions.ManagePresence)]
    public virtual Task<OperatorPresenceDto> SetStatusAsync([FromBody] SetPresenceInput input)
        => _presenceAppService.SetStatusAsync(input);

    [HttpPost("heartbeat")]
    [Authorize(LiveChatPermissions.ManagePresence)]
    public virtual Task<OperatorPresenceDto> HeartbeatAsync()
        => _presenceAppService.HeartbeatAsync();

    [HttpGet("me")]
    [Authorize(LiveChatPermissions.ManagePresence)]
    public virtual Task<OperatorPresenceDto> GetMyStatusAsync()
        => _presenceAppService.GetMyStatusAsync();
}
