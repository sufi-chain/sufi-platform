using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.SufiCom.Chat.Integration;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Controllers.Integration;

/// <summary>
/// HTTP surface for <see cref="IChatIntegrationService"/>.
/// </summary>
[Authorize]
[RemoteService(Name = ChatRemoteServiceConsts.RemoteServiceName)]
[Area(ChatRemoteServiceConsts.ModuleName)]
[ControllerName("ChatIntegration")]
[Route("integration-api/chat")]
public class ChatIntegrationController : SufiControllerBase, IChatIntegrationService
{
    protected IChatIntegrationService IntegrationService { get; }

    public ChatIntegrationController(IChatIntegrationService integrationService)
    {
        IntegrationService = integrationService;
    }

    [HttpPost]
    [Route("sessions")]
    public virtual Task<ChatSessionDto> CreateSessionAsync([FromBody] CreateChatSessionInput input)
    {
        return IntegrationService.CreateSessionAsync(input);
    }

    [HttpPost]
    [Route("sessions/playground")]
    public virtual Task<ChatSessionDto> CreateOwnedPlaygroundSessionAsync(
        [FromBody] CreateOwnedPlaygroundSessionInput input)
    {
        return IntegrationService.CreateOwnedPlaygroundSessionAsync(input);
    }

    [HttpGet]
    [Route("sessions/{sessionId}")]
    public virtual Task<ChatSessionDto> GetSessionAsync(Guid sessionId)
    {
        return IntegrationService.GetSessionAsync(sessionId);
    }

    [HttpGet]
    [Route("sessions/{sessionId}/owned")]
    public virtual Task<ChatSessionDto> GetOwnedSessionAsync(Guid sessionId)
    {
        return IntegrationService.GetOwnedSessionAsync(sessionId);
    }

    [HttpPost]
    [Route("sessions/{sessionId}/close")]
    public virtual Task CloseSessionAsync(Guid sessionId, [FromBody] CloseChatSessionInput? input = null)
    {
        return IntegrationService.CloseSessionAsync(sessionId, input);
    }

    [HttpPost]
    [Route("sessions/{sessionId}/owned/close")]
    public virtual Task CloseOwnedSessionAsync(Guid sessionId)
    {
        return IntegrationService.CloseOwnedSessionAsync(sessionId);
    }

    [HttpDelete]
    [Route("sessions/{sessionId}/owned")]
    public virtual Task DeleteOwnedSessionAsync(Guid sessionId)
    {
        return IntegrationService.DeleteOwnedSessionAsync(sessionId);
    }

    [HttpGet]
    [Route("sessions/my")]
    [Authorize(ChatPermissions.Sessions.Default)]
    public virtual Task<PagedResultDto<ChatSessionListDto>> GetMySessionsAsync(GetMyChatSessionsInput input)
    {
        return IntegrationService.GetMySessionsAsync(input);
    }

    [HttpPut]
    [Route("sessions/{sessionId}/title")]
    public virtual Task<ChatSessionDto> UpdateSessionTitleAsync(
        Guid sessionId,
        [FromBody] UpdateChatSessionTitleInput input)
    {
        return IntegrationService.UpdateSessionTitleAsync(sessionId, input);
    }

    [HttpPut]
    [Route("sessions/{sessionId}/owned/title")]
    public virtual Task<ChatSessionDto> UpdateOwnedSessionTitleAsync(
        Guid sessionId,
        [FromBody] UpdateChatSessionTitleInput input)
    {
        return IntegrationService.UpdateOwnedSessionTitleAsync(sessionId, input);
    }

    [HttpPost]
    [Route("messages/bot")]
    public virtual Task<Guid> PostBotMessageAsync([FromBody] PostBotMessageInput input)
    {
        return IntegrationService.PostBotMessageAsync(input);
    }

    [HttpPost]
    [Route("messages/visitor")]
    public virtual Task<Guid> PostVisitorMessageAsync([FromBody] PostVisitorMessageInput input)
    {
        return IntegrationService.PostVisitorMessageAsync(input);
    }

    [HttpPost]
    [Route("messages/operator")]
    public virtual Task<Guid> PostOperatorMessageAsync([FromBody] PostOperatorMessageInput input)
    {
        return IntegrationService.PostOperatorMessageAsync(input);
    }

    [HttpPost]
    [Route("messages/owned/user")]
    public virtual Task<Guid> PostOwnedUserMessageAsync([FromBody] PostOwnedMessageInput input)
    {
        return IntegrationService.PostOwnedUserMessageAsync(input);
    }

    [HttpPost]
    [Route("messages/owned/assistant")]
    public virtual Task<Guid> PostOwnedAssistantMessageAsync([FromBody] PostOwnedMessageInput input)
    {
        return IntegrationService.PostOwnedAssistantMessageAsync(input);
    }

    [HttpGet]
    [Route("messages")]
    public virtual Task<PagedResultDto<ChatMessageDto>> GetMessagesAsync(GetChatMessageListInput input)
    {
        return IntegrationService.GetMessagesAsync(input);
    }

    [HttpGet]
    [Route("messages/owned")]
    public virtual Task<PagedResultDto<ChatMessageDto>> GetOwnedMessagesAsync(GetChatMessageListInput input)
    {
        return IntegrationService.GetOwnedMessagesAsync(input);
    }
}
