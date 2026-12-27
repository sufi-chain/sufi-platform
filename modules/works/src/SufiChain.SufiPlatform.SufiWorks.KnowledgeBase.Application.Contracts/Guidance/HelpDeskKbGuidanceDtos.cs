using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Guidance;

public class SearchProjectGuidanceInput
{
    [Required]
    public string ProjectSlug { get; set; } = string.Empty;

    [Required]
    public string Query { get; set; } = string.Empty;
}

public class ProjectGuidanceResultDto
{
    public string ProjectSlug { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Message { get; set; }
    public List<ProjectGuidanceArticleDto> Articles { get; set; } = [];
}

public class ProjectGuidanceArticleDto
{
    public Guid ArticleId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string LanguageCode { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public ProjectGuidanceCitationDto Citation { get; set; } = new();
}

public class ProjectGuidanceCitationDto
{
    public Guid ProjectId { get; set; }
    public string ProjectSlug { get; set; } = string.Empty;
    public Guid ArticleId { get; set; }
    public string ArticleSlug { get; set; } = string.Empty;
    public string LanguageCode { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public Guid? VersionId { get; set; }
    public int? VersionNumber { get; set; }
    public string? ContentSha256 { get; set; }
    public string EvidenceStatus { get; set; } = "unverified";
    public string? EvidenceToolName { get; set; }
}
