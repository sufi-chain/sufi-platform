using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;

public class ArticleAlreadyPublishedException : BusinessException
{
    public ArticleAlreadyPublishedException(Guid articleId) : base(KnowledgeBaseErrorCodes.ArticleAlreadyPublished)
    {
        WithData("ArticleId", articleId);
    }
}
