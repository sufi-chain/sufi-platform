namespace SufiChain.SufiPlatform.SufiCom.Templates.AI;

public class TemplateEditorAiAssistResultDto
{
    public Guid? SessionId { get; set; }

    public bool PersistedChatSession { get; set; }

    public string AssistantMessage { get; set; } = string.Empty;

    public string? SuggestedContent { get; set; }

    public string? OriginalContent { get; set; }

    public bool RequiresDiffReview { get; set; }

    public string? WorkspaceName { get; set; }

    public int? TotalTokens { get; set; }

    public int PromptVersion { get; set; }

    public string? Model { get; set; }
}
