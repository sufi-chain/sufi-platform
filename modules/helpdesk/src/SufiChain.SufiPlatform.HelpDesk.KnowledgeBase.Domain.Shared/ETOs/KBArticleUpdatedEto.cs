using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.ETOs;

[Serializable]
[EventName("SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.ArticleUpdated")]
public class KBArticleUpdatedEto : KBArticleEto
{
}
