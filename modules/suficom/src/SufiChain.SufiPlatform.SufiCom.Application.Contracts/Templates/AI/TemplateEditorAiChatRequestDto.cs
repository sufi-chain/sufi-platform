using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.SufiCom.Templates.AI;

public class TemplateEditorAiChatRequestDto : TemplateEditorAiAssistInput
{
    public Guid? SessionId { get; set; }

    public bool PersistChatSession { get; set; }

    public Guid? ModelConfigurationId { get; set; }

    public string? ReasoningEffort { get; set; }

    public List<HooshvareChatMessageDto> ConversationHistory { get; set; } = new();
}
