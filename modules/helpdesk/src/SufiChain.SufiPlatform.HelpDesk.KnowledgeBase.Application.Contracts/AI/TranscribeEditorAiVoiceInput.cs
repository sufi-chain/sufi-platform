using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.AI;

public class TranscribeEditorAiVoiceInput
{
    [Required]
    public Guid ArticleId { get; set; }

    public Guid? SessionId { get; set; }

    [Required]
    public byte[] AudioData { get; set; } = Array.Empty<byte>();

    [Required]
    public string AudioFormat { get; set; } = "webm";

    [StringLength(KnowledgeBaseConsts.MaxLanguageCodeLength)]
    public string? LanguageCode { get; set; }

    public string? Prompt { get; set; }
}
