using System.Linq.Expressions;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using Volo.Abp.Specifications;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Specifications;

public class IndexableArticleSpecification : Specification<KBArticle>
{
    public override Expression<Func<KBArticle, bool>> ToExpression()
    {
        return article => article.Status == ArticleStatus.Published && !article.IsIndexed;
    }
}
