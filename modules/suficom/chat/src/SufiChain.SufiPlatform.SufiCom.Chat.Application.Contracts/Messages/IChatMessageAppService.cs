using SufiChain.SufiPlatform.Application.Dtos;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Messages;

public interface IChatMessageAppService : IApplicationService
{
    Task<ChatMessageDto> SendAsync(SendChatMessageInput input);

    Task<PagedResultDto<ChatMessageDto>> GetListAsync(GetChatMessageListInput input);

    Task DeleteAsync(Guid messageId);

    /// <summary>
    /// Soft-deletes every message in the session (ABP <c>ISoftDelete</c>).
    /// </summary>
    Task ClearSessionMessagesAsync(Guid sessionId);
}
