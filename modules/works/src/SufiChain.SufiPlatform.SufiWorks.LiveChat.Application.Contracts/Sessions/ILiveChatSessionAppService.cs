using SufiChain.SufiPlatform.SufiWorks.LiveChat.Transcripts;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;

/// <summary>
/// Session / queue / transcript + handoff commands. Handoff commands delegate to the
/// Phase 5 <c>ILiveChatHandoffService</c> (which enforces inbox-config gates, audits each
/// transition, and emits ETOs). Read methods project from <c>LiveChatSessionProfile</c>;
/// message content always comes from Chat via the transcript API.
/// </summary>
public interface ILiveChatSessionAppService : IApplicationService
{
    // Detail / listing
    Task<LiveChatSessionDto> GetAsync(Guid id);
    Task<PagedResultDto<LiveChatSessionListDto>> GetListAsync(GetLiveChatSessionsInput input);

    // Queue (derived)
    Task<PagedResultDto<LiveChatQueueListDto>> GetWaitingQueueAsync(GetWaitingQueueInput input);
    Task<PagedResultDto<LiveChatQueueListDto>> GetMyActiveAsync(Guid? inboxId = null, int maxResultCount = 100);
    Task<PagedResultDto<LiveChatQueueListDto>> GetAiActiveAsync(Guid? inboxId = null, int maxResultCount = 100);

    // Transcript
    Task<LiveChatTranscriptDto> GetTranscriptAsync(GetLiveChatTranscriptInput input);

    // Operator composer (delegates server-side to Chat; never exposes Chat APIs to the client)
    /// <returns>The persisted Chat message so the operator console can append without waiting for reload.</returns>
    Task<ChatMessageDto> SendOperatorReplyAsync(Guid id, SendOperatorReplyInput input);

    // Handoff commands (delegate to ILiveChatHandoffService)
    Task<LiveChatSessionDto> ClaimAsync(Guid id);
    Task<LiveChatSessionDto> TransferToOperatorAsync(Guid id, TransferToOperatorInput input);
    Task<LiveChatSessionDto> TakeOverAsync(Guid id);
    Task<LiveChatSessionDto> TransferToAiAsync(Guid id, TransferToAiInput input);
    Task<LiveChatSessionDto> ReturnToWaitingAsync(Guid id);
    Task<LiveChatSessionDto> CloseAsync(Guid id);

    // Bulk admin close (clears abandoned/open dev-test sessions)
    Task<CloseStaleSessionsResultDto> BulkCloseAsync(BulkCloseSessionsInput input);
}
