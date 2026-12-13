using System.Linq.Expressions;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;
using Volo.Abp.Specifications;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Specifications;

public class PublishedArticleSpecification : Specification<KBArticle>
{
    public override Expression<Func<KBArticle, bool>> ToExpression()
    {
        return article => article.Status == ArticleStatus.Published;
    }
}
