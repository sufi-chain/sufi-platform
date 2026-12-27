using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Guidance;

public class GetArticleEvidenceInput
{
    public Guid ProjectId { get; set; }
    public Guid ArticleId { get; set; }
    public Guid VersionId { get; set; }

    [Required]
    [StringLength(KnowledgeBaseConsts.MaxLanguageCodeLength)]
    public string LanguageCode { get; set; } = string.Empty;

    [Range(0, int.MaxValue)]
    public int Offset { get; set; }

    [Range(2, 12000)]
    public int MaxCharacters { get; set; } = 4000;
}

public class ArticleEvidenceResultDto
{
    public string Status { get; set; } = "unavailable";
    public ProjectGuidanceCitationDto? Citation { get; set; }
    public string? Title { get; set; }
    public string? Content { get; set; }
    public int Offset { get; set; }
    public string OffsetUnit { get; set; } = "utf16-code-units";
    public int? NextOffset { get; set; }
    public bool IsTruncated { get; set; }
}
