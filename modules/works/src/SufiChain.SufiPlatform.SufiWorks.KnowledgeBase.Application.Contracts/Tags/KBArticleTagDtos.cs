namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Tags;

public class SearchKBArticleTagsInput
{
    public string? Filter { get; set; }

    public int MaxResultCount { get; set; } = 20;
}

public class CreateKBArticleTagDto
{
    public string Name { get; set; } = string.Empty;
}

public class SyncKBArticleTagsInput
{
    public List<Guid> TagIds { get; set; } = [];
}
