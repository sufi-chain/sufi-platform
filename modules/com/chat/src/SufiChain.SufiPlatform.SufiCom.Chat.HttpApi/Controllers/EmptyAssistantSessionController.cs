using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Controllers;

[Area(ChatRemoteServiceConsts.ModuleName)]
[Route("api/chat/empty-assistant-sessions")]
public class EmptyAssistantSessionController : ChatController, IEmptyAssistantSessionAppService
{
    private readonly IEmptyAssistantSessionAppService _service;

    public EmptyAssistantSessionController(IEmptyAssistantSessionAppService service)
    {
        _service = service;
    }

    [HttpGet("preview")]
    [Authorize(ChatPermissions.Sessions.Manage)]
    public virtual Task<int> PreviewAsync()
    {
        return _service.PreviewAsync();
    }

    [HttpPost("close")]
    [Authorize(ChatPermissions.Sessions.Manage)]
    public virtual Task<int> CloseAsync()
    {
        return _service.CloseAsync();
    }
}
