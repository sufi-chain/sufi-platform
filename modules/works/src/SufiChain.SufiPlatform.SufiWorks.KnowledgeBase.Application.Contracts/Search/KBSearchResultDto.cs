namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Search;

public class KBSearchResultDto
{
    public Guid ArticleId { get; set; }

    public Guid ProjectId { get; set; }

    public Guid CategoryId { get; set; }

    public string LanguageCode { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string? Snippet { get; set; }

    public string? HighlightedTitle { get; set; }

    public string? HighlightedSnippet { get; set; }

    public IReadOnlyList<string> Tags { get; set; } = Array.Empty<string>();

    public long ViewCount { get; set; }

    public DateTime? LastModificationTime { get; set; }

    public DateTime CreationTime { get; set; }
}
