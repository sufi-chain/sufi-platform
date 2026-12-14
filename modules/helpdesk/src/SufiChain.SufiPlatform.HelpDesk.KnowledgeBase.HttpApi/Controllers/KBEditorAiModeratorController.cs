using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.AI;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using Volo.Abp;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Controllers;

[Area(KnowledgeBaseConsts.ModuleName)]
[RemoteService(Name = KnowledgeBaseConsts.ModuleName)]
[Route("api/helpdesk/kb/editor-ai")]
public class KBEditorAiModeratorController : SufiControllerBase, IKBEditorAiModeratorAppService
{
    private readonly IKBEditorAiModeratorAppService _editorAiModeratorAppService;

    public KBEditorAiModeratorController(IKBEditorAiModeratorAppService editorAiModeratorAppService)
    {
        _editorAiModeratorAppService = editorAiModeratorAppService;
    }

    [HttpGet("articles/{articleId:guid}/session")]
    public virtual Task<EditorAiSessionDto?> FindAssistantSessionAsync(Guid articleId)
    {
        return _editorAiModeratorAppService.FindAssistantSessionAsync(articleId);
    }

    [HttpPost("articles/{articleId:guid}/session")]
    public virtual Task<EditorAiSessionDto> GetOrCreateAssistantSessionAsync(Guid articleId)
    {
        return _editorAiModeratorAppService.GetOrCreateAssistantSessionAsync(articleId);
    }

    [HttpGet("messages")]
    public virtual Task<PagedResultDto<EditorAiMessageDto>> GetMessagesAsync(GetEditorAiMessagesInput input)
    {
        return _editorAiModeratorAppService.GetMessagesAsync(input);
    }

    [HttpPost("messages/send")]
    public virtual Task<EditorAiMessageDto> SendMessageAsync(SendEditorAiMessageInput input)
    {
        return _editorAiModeratorAppService.SendMessageAsync(input);
    }

    [HttpPost("voice/transcribe")]
    public virtual Task<EditorAiVoiceTranscriptionDto> TranscribeVoiceAsync(TranscribeEditorAiVoiceInput input)
    {
        return _editorAiModeratorAppService.TranscribeVoiceAsync(input);
    }

    [HttpPost("sessions/{sessionId:guid}/clear")]
    public virtual Task ClearAssistantSessionAsync(Guid sessionId)
    {
        return _editorAiModeratorAppService.ClearAssistantSessionAsync(sessionId);
    }

    [HttpGet("projects/{projectId:guid}/hooshvare")]
    public virtual Task<ArticleEditorHooshvareDto> GetArticleEditorHooshvareAsync(Guid projectId)
    {
        return _editorAiModeratorAppService.GetArticleEditorHooshvareAsync(projectId);
    }
}
