using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;

public class DuplicateArticleSlugException : BusinessException
{
    public DuplicateArticleSlugException(Guid projectId, string languageCode, string slug) : base(KnowledgeBaseErrorCodes.DuplicateArticleSlug)
    {
        WithData("ProjectId", projectId);
        WithData("LanguageCode", languageCode);
        WithData("Slug", slug);
    }
}
