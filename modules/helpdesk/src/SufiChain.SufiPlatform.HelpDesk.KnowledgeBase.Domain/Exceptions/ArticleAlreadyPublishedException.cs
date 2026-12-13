using Volo.Abp;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase;

public class ArticleAlreadyPublishedException : BusinessException
{
    public ArticleAlreadyPublishedException(Guid articleId) : base(KnowledgeBaseErrorCodes.ArticleAlreadyPublished)
    {
        WithData("ArticleId", articleId);
    }
}
