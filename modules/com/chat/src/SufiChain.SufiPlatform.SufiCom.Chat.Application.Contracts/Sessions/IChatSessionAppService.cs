using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiCom.Chat.Integration;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

public interface IChatSessionAppService : IApplicationService
{
    Task<ChatSessionDto> CreateAsync(CreateChatSessionInput input);

    Task<ChatSessionDto> GetAsync(Guid id);

    Task<PagedResultDto<ChatSessionListDto>> GetListAsync(GetChatSessionListInput input);

    Task<PagedResultDto<ChatSessionListDto>> GetOperatorInboxAsync(GetOperatorInboxInput input);

    Task<List<ChatInboxChannelDto>> GetOperatorChannelsAsync();

    Task<List<ChatInboxChannelDto>> GetTransferChannelsAsync();

    Task<ChatSessionDto> TransferToChannelAsync(Guid id, TransferChatSessionInput input);

    Task CloseAsync(Guid id, CloseChatSessionInput? input = null);

    Task CloseMySessionAsync(Guid id);

    Task DeleteMySessionAsync(Guid id);

    Task<ChatSessionDto> UpdateMySessionTitleAsync(Guid id, UpdateChatSessionTitleInput input);

    Task AddParticipantAsync(Guid sessionId, AddChatParticipantInput input);

    Task RemoveParticipantAsync(Guid sessionId, Guid participantId);

    Task<PagedResultDto<ChatSessionListDto>> GetMySessionsAsync(GetMyChatSessionsInput input);

    Task<ChatSessionDto> GetOrCreateDirectSessionAsync(GetOrCreateDirectSessionInput input);

    Task<ChatSessionDto> CreateGroupSessionAsync(CreateGroupChatSessionInput input);

    Task<ChatSessionDto> JoinGroupSessionAsync(Guid sessionId);

    Task LeaveGroupSessionAsync(Guid sessionId);
}
