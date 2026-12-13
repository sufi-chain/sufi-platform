using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Permissions;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Ticketing;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Controllers;

[Area(LiveChatRemoteServiceConsts.ModuleName)]
[Route("api/admin/livechat/tickets")]
public class LiveChatTicketController : LiveChatController, ILiveChatTicketAppService
{
    private readonly ILiveChatTicketAppService _ticketAppService;

    public LiveChatTicketController(ILiveChatTicketAppService ticketAppService)
    {
        _ticketAppService = ticketAppService;
    }

    [HttpPost("from-chat")]
    [Authorize(LiveChatPermissions.CreateTicket)]
    public virtual Task<CreatedTicketFromChatResult> CreateFromChatAsync([FromBody] CreateTicketFromChatInput input)
        => _ticketAppService.CreateFromChatAsync(input);

    [HttpGet("available")]
    [Authorize(LiveChatPermissions.CreateTicket)]
    public virtual Task<bool> IsTicketingAvailableAsync()
        => _ticketAppService.IsTicketingAvailableAsync();
}
