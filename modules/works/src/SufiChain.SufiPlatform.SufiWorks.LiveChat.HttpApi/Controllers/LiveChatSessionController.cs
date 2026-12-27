using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Permissions;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Transcripts;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Controllers;

[Area(LiveChatRemoteServiceConsts.ModuleName)]
[Route("api/admin/livechat/sessions")]
public class LiveChatSessionController : LiveChatController, ILiveChatSessionAppService
{
    private readonly ILiveChatSessionAppService _sessionAppService;

    public LiveChatSessionController(ILiveChatSessionAppService sessionAppService)
    {
        _sessionAppService = sessionAppService;
    }

    [HttpGet("{id}")]
    [Authorize(LiveChatPermissions.Sessions.View)]
    public virtual Task<LiveChatSessionDto> GetAsync(Guid id)
        => _sessionAppService.GetAsync(id);

    [HttpGet]
    [Authorize(LiveChatPermissions.Sessions.View)]
    public virtual Task<PagedResultDto<LiveChatSessionListDto>> GetListAsync([FromQuery] GetLiveChatSessionsInput input)
        => _sessionAppService.GetListAsync(input);

    [HttpGet("queue/waiting")]
    [Authorize(LiveChatPermissions.Sessions.View)]
    public virtual Task<PagedResultDto<LiveChatQueueListDto>> GetWaitingQueueAsync([FromQuery] GetWaitingQueueInput input)
        => _sessionAppService.GetWaitingQueueAsync(input);

    [HttpGet("queue/my-active")]
    [Authorize(LiveChatPermissions.Sessions.View)]
    public virtual Task<PagedResultDto<LiveChatQueueListDto>> GetMyActiveAsync([FromQuery] Guid? inboxId, [FromQuery] int maxResultCount = 100)
        => _sessionAppService.GetMyActiveAsync(inboxId, maxResultCount);

    [HttpGet("queue/ai-active")]
    [Authorize(LiveChatPermissions.Sessions.View)]
    public virtual Task<PagedResultDto<LiveChatQueueListDto>> GetAiActiveAsync([FromQuery] Guid? inboxId, [FromQuery] int maxResultCount = 100)
        => _sessionAppService.GetAiActiveAsync(inboxId, maxResultCount);

    [HttpGet("{id}/transcript")]
    [Authorize(LiveChatPermissions.ViewTranscripts)]
    public virtual Task<LiveChatTranscriptDto> GetTranscriptAsync([FromRoute] Guid id, [FromQuery] bool includeInternal = false)
        => _sessionAppService.GetTranscriptAsync(new GetLiveChatTranscriptInput { SessionProfileId = id, IncludeInternal = includeInternal });

    Task<LiveChatTranscriptDto> ILiveChatSessionAppService.GetTranscriptAsync(GetLiveChatTranscriptInput input)
        => _sessionAppService.GetTranscriptAsync(input);

    [HttpPost("{id}/claim")]
    [Authorize(LiveChatPermissions.Handoff.Default)]
    public virtual Task<LiveChatSessionDto> ClaimAsync(Guid id)
        => _sessionAppService.ClaimAsync(id);

    [HttpPost("{id}/transfer/operator")]
    [Authorize(LiveChatPermissions.Handoff.Transfer)]
    public virtual Task<LiveChatSessionDto> TransferToOperatorAsync(Guid id, [FromBody] TransferToOperatorInput input)
        => _sessionAppService.TransferToOperatorAsync(id, input);

    [HttpPost("{id}/take-over")]
    [Authorize(LiveChatPermissions.Handoff.TakeOver)]
    public virtual Task<LiveChatSessionDto> TakeOverAsync(Guid id)
        => _sessionAppService.TakeOverAsync(id);

    [HttpPost("{id}/transfer/ai")]
    [Authorize(LiveChatPermissions.Handoff.GiveToAi)]
    public virtual Task<LiveChatSessionDto> TransferToAiAsync(Guid id, [FromBody] TransferToAiInput input)
        => _sessionAppService.TransferToAiAsync(id, input);

    [HttpPost("{id}/return-to-waiting")]
    [Authorize(LiveChatPermissions.Handoff.Default)]
    public virtual Task<LiveChatSessionDto> ReturnToWaitingAsync(Guid id)
        => _sessionAppService.ReturnToWaitingAsync(id);

    [HttpPost("{id}/reply")]
    [Authorize(LiveChatPermissions.Handoff.Default)]
    public virtual Task<ChatMessageDto> SendOperatorReplyAsync(Guid id, [FromBody] SendOperatorReplyInput input)
        => _sessionAppService.SendOperatorReplyAsync(id, input);

    [HttpPost("{id}/close")]
    [Authorize(LiveChatPermissions.Sessions.Close)]
    public virtual Task<LiveChatSessionDto> CloseAsync(Guid id)
        => _sessionAppService.CloseAsync(id);

    /// <summary>
    /// Closes abandoned/open dev-test sessions in bulk. <c>closeAllOpen=true</c> closes
    /// every still-open session; otherwise only sessions idle since <c>olderThanUtc</c>.
    /// </summary>
    [HttpPost("bulk-close")]
    [Authorize(LiveChatPermissions.Sessions.Close)]
    public virtual Task<CloseStaleSessionsResultDto> BulkCloseAsync([FromBody] BulkCloseSessionsInput input)
        => _sessionAppService.BulkCloseAsync(input);
}
