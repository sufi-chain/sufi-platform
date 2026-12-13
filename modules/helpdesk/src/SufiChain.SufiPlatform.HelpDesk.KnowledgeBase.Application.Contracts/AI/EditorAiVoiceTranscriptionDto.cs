namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.AI;

public class EditorAiVoiceTranscriptionDto
{
    public string Text { get; set; } = string.Empty;

    public string? Language { get; set; }

    public string? Model { get; set; }

    public int? TotalTokens { get; set; }
}
