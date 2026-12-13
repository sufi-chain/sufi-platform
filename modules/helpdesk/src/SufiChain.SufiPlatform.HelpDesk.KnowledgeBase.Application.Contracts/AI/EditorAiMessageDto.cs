namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.AI;

public class EditorAiMessageDto
{
    public Guid Id { get; set; }

    public Guid SessionId { get; set; }

    public string Role { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public string SenderKind { get; set; } = string.Empty;

    public DateTime CreationTime { get; set; }

    public string? SuggestedMarkdown { get; set; }

    public string? OriginalMarkdown { get; set; }

    public bool RequiresDiffReview { get; set; }

    public EditorAiActionType? Action { get; set; }
}
