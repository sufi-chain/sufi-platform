using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using Volo.Abp;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Integration;

/// <summary>
/// Cross-module Chat contract (request/response). Prefer this over in-proc
/// <see cref="IChatSessionAppService"/> / <see cref="IChatMessageAppService"/>.
/// </summary>
[IntegrationService]
public interface IChatIntegrationService : IApplicationService
{
    /// <summary>Creates a chat session for cross-module hooshvares / assistants.</summary>
    Task<ChatSessionDto> CreateSessionAsync(CreateChatSessionInput input);

    /// <summary>Creates an internal, externally orchestrated playground session owned by the current user.</summary>
    Task<ChatSessionDto> CreateOwnedPlaygroundSessionAsync(CreateOwnedPlaygroundSessionInput input);

    /// <summary>Gets a session by id.</summary>
    Task<ChatSessionDto> GetSessionAsync(Guid sessionId);

    /// <summary>Gets a session only when it belongs to the current user.</summary>
    Task<ChatSessionDto> GetOwnedSessionAsync(Guid sessionId);

    /// <summary>Closes a session.</summary>
    Task CloseSessionAsync(Guid sessionId, CloseChatSessionInput? input = null);

    /// <summary>Closes a session only when it belongs to the current user.</summary>
    Task CloseOwnedSessionAsync(Guid sessionId);

    /// <summary>Soft-deletes a session only when it belongs to the current user.</summary>
    Task DeleteOwnedSessionAsync(Guid sessionId);

    /// <summary>Lists the current user's sessions with server-side assistant and origin filters.</summary>
    Task<PagedResultDto<ChatSessionListDto>> GetMySessionsAsync(GetMyChatSessionsInput input);

    /// <summary>Updates a session title for cross-module hooshvares / assistants.</summary>
    Task<ChatSessionDto> UpdateSessionTitleAsync(Guid sessionId, UpdateChatSessionTitleInput input);

    /// <summary>Updates a session title only when it belongs to the current user.</summary>
    Task<ChatSessionDto> UpdateOwnedSessionTitleAsync(Guid sessionId, UpdateChatSessionTitleInput input);

    /// <summary>Posts an assistant/bot message; returns the created message id.</summary>
    Task<Guid> PostBotMessageAsync(PostBotMessageInput input);

    /// <summary>Posts a visitor message (LiveChat widget proxy); returns the created message id.</summary>
    Task<Guid> PostVisitorMessageAsync(PostVisitorMessageInput input);

    /// <summary>Posts an operator/user message; returns the created message id.</summary>
    Task<Guid> PostOperatorMessageAsync(PostOperatorMessageInput input);

    /// <summary>Posts a current-user message to a session owned by that user.</summary>
    Task<Guid> PostOwnedUserMessageAsync(PostOwnedMessageInput input);

    /// <summary>Posts an assistant message to a session owned by the current user.</summary>
    Task<Guid> PostOwnedAssistantMessageAsync(PostOwnedMessageInput input);

    /// <summary>Lists messages for a session.</summary>
    Task<PagedResultDto<ChatMessageDto>> GetMessagesAsync(GetChatMessageListInput input);

    /// <summary>Lists messages only when the session belongs to the current user.</summary>
    Task<PagedResultDto<ChatMessageDto>> GetOwnedMessagesAsync(GetChatMessageListInput input);
}
