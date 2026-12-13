namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;

/// <summary>
/// Anonymous article payload. It carries the requested published body and the offered-language links the public page uses to switch language.
/// </summary>
public class KBPublicArticleDto
{
    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }
    public Guid CategoryId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string LanguageCode { get; set; } = string.Empty;
    public DateTime CreationTime { get; set; }
    public DateTime? LastModificationTime { get; set; }
    public int? VersionNumber { get; set; }
    public DateTime? PublishedTime { get; set; }
    public string? AuthorName { get; set; }
    public List<KBPublicArticleLanguageDto> Languages { get; set; } = [];
}

public class KBPublicArticleLanguageDto
{
    public string LanguageCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
}

/// <summary>
/// Anonymous article list row. It carries the fields the public catalog renders and omits tenant and audit identity.
/// </summary>
public class KBPublicArticleListDto
{
    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }
    public Guid CategoryId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string LanguageCode { get; set; } = string.Empty;
    public DateTime CreationTime { get; set; }
}
