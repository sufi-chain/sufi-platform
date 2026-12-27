using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.ETOs;

[Serializable]
[EventName("SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.ArticleUpdated")]
public class KBArticleUpdatedEto : KBArticleEto
{
}
