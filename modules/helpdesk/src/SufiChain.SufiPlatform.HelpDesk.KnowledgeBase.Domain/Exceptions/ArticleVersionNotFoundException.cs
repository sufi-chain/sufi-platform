using Volo.Abp;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase;

public class ArticleVersionNotFoundException : BusinessException
{
    public ArticleVersionNotFoundException(Guid articleId, int versionNumber)
        : base(KnowledgeBaseErrorCodes.ArticleVersionNotFound)
    {
        WithData("ArticleId", articleId);
        WithData("VersionNumber", versionNumber);
    }
}
