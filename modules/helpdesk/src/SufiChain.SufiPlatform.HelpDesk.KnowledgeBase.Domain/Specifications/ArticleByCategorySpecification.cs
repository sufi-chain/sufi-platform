using System.Linq.Expressions;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;
using Volo.Abp.Specifications;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Specifications;

public class ArticleByCategorySpecification : Specification<KBArticle>
{
    private readonly Guid _categoryId;

    public ArticleByCategorySpecification(Guid categoryId)
    {
        _categoryId = categoryId;
    }

    public override Expression<Func<KBArticle, bool>> ToExpression()
    {
        return article => article.CategoryId == _categoryId;
    }
}
