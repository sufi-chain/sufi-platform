using Volo.Abp;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase;

public class ArticleNotPublishedException : BusinessException
{
    public ArticleNotPublishedException(Guid articleId) : base(KnowledgeBaseErrorCodes.ArticleNotPublished)
    {
        WithData("ArticleId", articleId);
    }
}
