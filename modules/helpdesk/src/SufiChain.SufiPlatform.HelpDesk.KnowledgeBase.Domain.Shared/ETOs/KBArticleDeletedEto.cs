using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.ETOs;

[Serializable]
[EventName("SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.ArticleDeleted")]
public class KBArticleDeletedEto : KBArticleEto
{
}
