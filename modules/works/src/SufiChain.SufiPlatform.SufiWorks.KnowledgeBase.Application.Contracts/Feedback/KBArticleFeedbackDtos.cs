using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Feedback;

public class CreateKBArticleFeedbackDto
{
    [Required]
    public Guid ProjectId { get; set; }

    [Required]
    public Guid ArticleId { get; set; }

    [Required]
    public string LanguageCode { get; set; } = string.Empty;

    public bool Helpful { get; set; }

    [StringLength(1024)]
    public string? Comment { get; set; }

    [StringLength(64)]
    public string? VisitorId { get; set; }
}

public class KBArticleFeedbackResultDto
{
    public Guid Id { get; set; }
    public Guid? TenantId { get; set; }
    public Guid ProjectId { get; set; }
    public Guid ArticleId { get; set; }
    public string LanguageCode { get; set; } = string.Empty;
    public bool Helpful { get; set; }
    public DateTime CreationTime { get; set; }
    public bool AlreadyRecorded { get; set; }
}
