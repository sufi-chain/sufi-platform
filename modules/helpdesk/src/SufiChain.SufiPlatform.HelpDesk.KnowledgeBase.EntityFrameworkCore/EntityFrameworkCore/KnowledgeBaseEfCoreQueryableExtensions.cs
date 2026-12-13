using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.EntityFrameworkCore;

public static class KnowledgeBaseEfCoreQueryableExtensions
{
    public static IQueryable<KBArticle> IncludeDetails(this IQueryable<KBArticle> queryable, bool include = true)
    {
        return include
            ? queryable.Include(x => x.Translations).Include(x => x.Versions).Include(x => x.Attachments)
            : queryable;
    }
}
