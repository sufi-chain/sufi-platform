using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Controllers;

[Area(ChatRemoteServiceConsts.ModuleName)]
[Route("api/chat/composer/hooshvare")]
public class ChatOperatorHooshvareController : ChatController, IChatOperatorHooshvareAppService
{
    private readonly IChatOperatorHooshvareAppService _hooshvareAppService;

    public ChatOperatorHooshvareController(IChatOperatorHooshvareAppService hooshvareAppService)
    {
        _hooshvareAppService = hooshvareAppService;
    }

    [HttpPost("assist")]
    [Authorize(ChatPermissions.Inbox.Reply)]
    public virtual Task<ChatOperatorHooshvareResultDto> AssistAsync([FromBody] ChatOperatorHooshvareInput input)
    {
        return _hooshvareAppService.AssistAsync(input);
    }
}
