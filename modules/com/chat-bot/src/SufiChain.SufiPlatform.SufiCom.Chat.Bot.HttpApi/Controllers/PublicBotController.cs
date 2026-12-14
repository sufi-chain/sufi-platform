using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Runtime;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Controllers;

/// <summary>
/// Public runtime routes. CORS is the host policy (App:CorsOrigins and Branding:DomainFormats).
/// Anonymous calls are limited by the chat usage guard on session start and each message.
/// This controller does not add another rate-limit policy.
/// </summary>
[RemoteService(Name = ChatBotRemoteServiceConsts.RemoteServiceName)]
[Area(ChatBotRemoteServiceConsts.ModuleName)]
[ApiExplorerSettings(GroupName = "ChatBot")]
[Route("api/chat-bot/public")]
public class PublicBotController : SufiControllerBase, IBotConversationOrchestrator
{
    protected IBotConversationOrchestrator Orchestrator { get; }

    public PublicBotController(IBotConversationOrchestrator orchestrator)
    {
        Orchestrator = orchestrator;
    }

    [HttpPost("start")]
    [AllowAnonymous]
    public virtual Task<PublicBotTurnDto> StartAsync([FromBody] StartPublicBotInput input)
    {
        return Orchestrator.StartAsync(input);
    }

    [HttpPost("message")]
    [AllowAnonymous]
    public virtual Task<PublicBotTurnDto> MessageAsync([FromBody] PublicBotMessageInput input)
    {
        return Orchestrator.MessageAsync(input);
    }

    [HttpPost("/api/chat-bot/agent/start")]
    [Authorize(ChatBotPermissions.Bots.Manage)]
    public virtual Task<PublicBotTurnDto> StartAgentAsync([FromBody] StartAgentQuestionsInput input)
    {
        return Orchestrator.StartAgentAsync(input);
    }
}
