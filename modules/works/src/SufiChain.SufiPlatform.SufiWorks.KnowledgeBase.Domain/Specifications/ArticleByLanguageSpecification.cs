using System.Linq.Expressions;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using Volo.Abp.Specifications;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Specifications;

public class ArticleByLanguageSpecification : Specification<KBArticle>
{
    private readonly string _languageCode;

    public ArticleByLanguageSpecification(string languageCode)
    {
        _languageCode = languageCode;
    }

    public override Expression<Func<KBArticle, bool>> ToExpression()
    {
        return article => article.Translations.Any(translation => translation.LanguageCode == _languageCode);
    }
}
