using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.AI;

public class SendEditorAiMessageInput
{
    [Required]
    public Guid ProjectId { get; set; }

    [Required]
    public Guid ArticleId { get; set; }

    public Guid? SessionId { get; set; }

    public Guid? VersionId { get; set; }

    [Required]
    [StringLength(KnowledgeBaseConsts.MaxLanguageCodeLength)]
    public string LanguageCode { get; set; } = string.Empty;

    public EditorAiActionType Action { get; set; }

    [Required]
    public string Message { get; set; } = string.Empty;

    public string? ArticleTitle { get; set; }

    public string? ArticleSlug { get; set; }

    public string? ArticleContent { get; set; }

    public string? SelectedMarkdown { get; set; }

    public int? SelectionStart { get; set; }

    public int? SelectionEnd { get; set; }
}
