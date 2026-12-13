using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.ETOs;

[Serializable]
[EventName("SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.ArticlePublished")]
public class KBArticlePublishedEto : KBArticleEto
{
}
