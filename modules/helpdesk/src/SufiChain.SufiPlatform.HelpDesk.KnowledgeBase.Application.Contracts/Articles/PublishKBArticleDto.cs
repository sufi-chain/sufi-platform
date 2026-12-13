using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;

public class PublishKBArticleDto
{
    [StringLength(KnowledgeBaseConsts.MaxCommitMessageLength)]
    public string? CommitMessage { get; set; }
}
