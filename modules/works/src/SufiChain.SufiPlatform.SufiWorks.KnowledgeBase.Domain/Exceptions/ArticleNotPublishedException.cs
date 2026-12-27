using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;

public class ArticleNotPublishedException : BusinessException
{
    public ArticleNotPublishedException(Guid articleId) : base(KnowledgeBaseErrorCodes.ArticleNotPublished)
    {
        WithData("ArticleId", articleId);
    }
}
