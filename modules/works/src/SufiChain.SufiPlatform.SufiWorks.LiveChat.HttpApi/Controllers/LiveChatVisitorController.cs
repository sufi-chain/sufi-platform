using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Visitor;
using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Controllers;

/// <summary>
/// Public visitor surface. The browser widget and the visitor page call these anonymous
/// actions. LiveChatEmbedOriginMiddleware enforces each inbox allow-list:
/// a foreign <c>Origin</c> is rejected. An empty allow-list allows only this host.
/// This controller never surfaces embed tokens, workspace names, or API keys.
/// </summary>
[Area(LiveChatRemoteServiceConsts.ModuleName)]
[Route("api/public/livechat")]
[EnableRateLimiting(LiveChatVisitorController.RateLimitPolicy)]
[Authorize]
[TypeFilter(typeof(ChatClientErrorMvcFilter))]
public class LiveChatVisitorController : LiveChatController, ILiveChatVisitorAppService
{
    public const string RateLimitPolicy = "SufiWorksPublicChat";

    private readonly ILiveChatVisitorAppService _visitorAppService;

    public LiveChatVisitorController(ILiveChatVisitorAppService visitorAppService)
    {
        _visitorAppService = visitorAppService;
    }

    [HttpGet("inbox")]
    [AllowAnonymous]
    public virtual Task<LiveChatVisitorInboxDto> ResolveInboxAsync([FromQuery] string embedToken)
        => _visitorAppService.ResolveInboxAsync(embedToken);

    [HttpPost("contact")]
    [AllowAnonymous]
    public virtual Task<LiveChatVisitorContactDto> SubmitVisitorContactAsync([FromBody] SubmitVisitorContactInput input)
        => _visitorAppService.SubmitVisitorContactAsync(input);

    [HttpPost("intake")]
    [AllowAnonymous]
    public virtual Task<LiveChatIntakeProgressDto> GetIntakeProgressAsync([FromBody] LiveChatIntakeProgressInput input)
        => _visitorAppService.GetIntakeProgressAsync(input);

    [HttpPost("session")]
    [AllowAnonymous]
    public virtual Task<LiveChatVisitorSessionDto> StartSessionAsync([FromBody] StartVisitorSessionInput input)
        => _visitorAppService.StartSessionAsync(input);

    [HttpPost("message")]
    [AllowAnonymous]
    public virtual Task<LiveChatVisitorMessageDto> SendVisitorMessageAsync([FromBody] SendVisitorMessageInput input)
        => _visitorAppService.SendVisitorMessageAsync(input);

    [HttpPost("human")]
    [AllowAnonymous]
    public virtual Task RequestHumanAsync([FromBody] RequestHumanInput input)
        => _visitorAppService.RequestHumanAsync(input);

    [HttpGet("transcript/{chatSessionId}")]
    [AllowAnonymous]
    public virtual Task<LiveChatVisitorTranscriptDto> GetVisitorTranscriptAsync(
        Guid chatSessionId,
        [FromQuery] string? visitorToken = null)
        => _visitorAppService.GetVisitorTranscriptAsync(chatSessionId, visitorToken);

    [HttpPost("rating")]
    [AllowAnonymous]
    public virtual Task SubmitPostCloseRatingAsync([FromBody] SubmitVisitorRatingInput input)
        => _visitorAppService.SubmitPostCloseRatingAsync(input);
}
