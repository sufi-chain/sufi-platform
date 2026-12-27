using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;

public class InvalidArticleSlugException : BusinessException
{
    public InvalidArticleSlugException(string? slug) : base(KnowledgeBaseErrorCodes.InvalidArticleSlug)
    {
        WithData("Slug", slug ?? string.Empty);
    }
}
