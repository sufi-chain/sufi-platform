using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiCom.Templates.AI;

public interface IMessageTemplateEditorAiAppService : IApplicationService
{
    Task<bool> IsAvailableAsync();

    Task<TemplateEditorAiWorkspaceStateDto> GetHooshvareWorkspaceAsync();

    Task<TemplateEditorAiHooshvareStateDto> GetHooshvareStateAsync();

    Task<List<ChatSessionListDto>> GetSessionsAsync(TemplateEditorAiSessionListInput input);

    Task<ChatSessionDto> CreateSessionAsync(TemplateEditorAiSessionListInput input);

    Task<ChatSessionDto> GetSessionAsync(Guid sessionId);

    Task<List<ChatMessageDto>> GetMessagesAsync(Guid sessionId);

    Task<TemplateEditorAiAssistResultDto> AssistAsync(TemplateEditorAiAssistInput input);

    Task<TemplateEditorAiAssistResultDto> SendMessageAsync(TemplateEditorAiChatRequestDto input);

#if !NETSTANDARD2_0
    IAsyncEnumerable<TemplateEditorAiAssistResultDto> StreamAssistAsync(TemplateEditorAiAssistInput input);
#endif
}
