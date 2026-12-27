using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.ETOs;

[Serializable]
[EventName("SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.ArticleDeleted")]
public class KBArticleDeletedEto : KBArticleEto
{
}
