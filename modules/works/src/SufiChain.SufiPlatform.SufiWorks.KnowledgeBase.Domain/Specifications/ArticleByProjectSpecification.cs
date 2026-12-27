using System.Linq.Expressions;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using Volo.Abp.Specifications;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Specifications;

public class ArticleByProjectSpecification : Specification<KBArticle>
{
    private readonly Guid _projectId;

    public ArticleByProjectSpecification(Guid projectId)
    {
        _projectId = projectId;
    }

    public override Expression<Func<KBArticle, bool>> ToExpression()
    {
        return article => article.ProjectId == _projectId;
    }
}
