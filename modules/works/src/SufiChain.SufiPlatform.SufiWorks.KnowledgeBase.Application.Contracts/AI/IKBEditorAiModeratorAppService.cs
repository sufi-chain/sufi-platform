using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.AI;

public interface IKBEditorAiModeratorAppService : IApplicationService
{
    Task<EditorAiSessionDto?> FindAssistantSessionAsync(Guid articleId);

    Task<EditorAiSessionDto> GetOrCreateAssistantSessionAsync(Guid articleId);

    Task<PagedResultDto<EditorAiMessageDto>> GetMessagesAsync(GetEditorAiMessagesInput input);

    Task<EditorAiMessageDto> SendMessageAsync(SendEditorAiMessageInput input);

    Task<EditorAiVoiceTranscriptionDto> TranscribeVoiceAsync(TranscribeEditorAiVoiceInput input);

    Task ClearAssistantSessionAsync(Guid sessionId);

    Task<ArticleEditorHooshvareDto> GetArticleEditorHooshvareAsync(Guid projectId);
}
