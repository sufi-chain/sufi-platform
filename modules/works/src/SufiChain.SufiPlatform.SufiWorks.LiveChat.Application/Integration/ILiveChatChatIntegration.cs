using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiCom.Chat.ConversationLinks;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Transcripts;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Integration;

/// <summary>
/// Chat-ownership boundary: LiveChat persists NO message/session content. Operator and
/// AI replies are written through the Chat APIs; transcripts and conversation links are
/// read from Chat. This interface is the single seam LiveChat uses to touch Chat.
/// </summary>
public interface ILiveChatChatIntegration
{
    /// <summary>Send an operator reply via Chat and stamp first-response on the profile.</summary>
    Task<ChatMessageDto> SendOperatorReplyAsync(
        Guid chatSessionId,
        Guid operatorUserId,
        string body,
        Guid? sessionProfileId = null,
        IReadOnlyCollection<Guid>? attachmentFileIds = null,
        ChatMessageMetadataModel? metadata = null,
        bool isInternal = false,
        CancellationToken cancellationToken = default);

    /// <summary>Send an AI reply via Chat (Chat owns the ChatMessage row).</summary>
    Task<ChatMessageDto> SendAiReplyAsync(
        Guid chatSessionId,
        string body,
        Guid workspaceId,
        CancellationToken cancellationToken = default, Volo.Abp.Data.ExtraPropertyDictionary? sourceMetadata = null);

    /// <summary>Send a system message (e.g. "waiting for agent", "transferred").</summary>
    Task<ChatMessageDto> SendSystemMessageAsync(
        Guid chatSessionId,
        string body,
        CancellationToken cancellationToken = default);

    /// <summary>Send a visitor message via Chat (LiveChat validates session ownership before calling).</summary>
    Task<ChatMessageDto> PostVisitorMessageAsync(
        Guid chatSessionId,
        string body,
        string? anonymousVisitorId = null,
        IReadOnlyCollection<Guid>? attachmentFileIds = null,
        ChatMessageMetadataModel? metadata = null,
        Guid? sessionProfileId = null,
        CancellationToken cancellationToken = default);

    Task<ChatTranscriptDto> ExportTranscriptAsync(Guid chatSessionId, bool includeInternal = false, CancellationToken cancellationToken = default);

    Task<string> ExportTranscriptAsTextAsync(Guid chatSessionId, bool includeInternal = false, CancellationToken cancellationToken = default);

    /// <summary>Link a Chat session to an external entity (e.g. a HelpDesk ticket).</summary>
    Task<ConversationLinkDto> CreateConversationLinkAsync(Guid chatSessionId, string linkedEntityType, Guid linkedEntityId, string? linkRole = null, CancellationToken cancellationToken = default);

    /// <summary>Links attached to a session (used by create-ticket summary).</summary>
    Task<List<ConversationLinkDto>> GetSessionLinksAsync(Guid chatSessionId, CancellationToken cancellationToken = default);

    /// <summary>Close the underlying Chat session (LiveChat profile close must call this).</summary>
    Task CloseChatSessionAsync(
        Guid chatSessionId,
        Guid? closedByUserId = null,
        CancellationToken cancellationToken = default);
}
