using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.ETOs;

[Serializable]
[EventName("SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.ArticlePublished")]
public class KBArticlePublishedEto : KBArticleEto
{
}
