using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;

public class CompareKBArticleVersionsInput
{
    [Range(1, int.MaxValue)]
    public int SourceVersionNumber { get; set; }

    [Range(1, int.MaxValue)]
    public int TargetVersionNumber { get; set; }
}
